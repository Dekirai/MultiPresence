using Microsoft.Diagnostics.Runtime;

namespace MultiPresence.Models.SPEX
{
    internal static partial class MemoryReader
    {
        private static DataTarget? target;
        private static ClrRuntime? runtime;
        private static ClrAppDomain? domain;
        private static readonly Dictionary<string, string> english = new(StringComparer.Ordinal);
        private static ulong localisationIds;
        private static int localisationCount, processId;
        private static DateTime nextAttach;

        public static void Reset()
        {
            runtime?.Dispose();
            target?.Dispose();
            runtime = null;
            target = null;
            domain = null;
            english.Clear();
            localisationIds = 0;
            localisationCount = processId = 0;
            nextAttach = DateTime.MinValue;
        }

        public static GameSnapshot ReadSnapshot()
        {
            Attach();
            var contexts = Static("ParisEngine.dll", "Paris.Engine.Context.ContextManager", "_singleton");
            var context = CurrentContext(contexts);
            if (context.IsNull) return new GameSnapshot { State = "Loading" };

            var snapshot = ReadContext(context);
            if (snapshot.State is "Loading" or "Default") return snapshot;
            snapshot = ReadPlayers(snapshot);
            if (CurrentContext(contexts).Address != context.Address) return new GameSnapshot { State = "Loading" };
            return snapshot;
        }

        private static void Attach()
        {
            var process = Hypervisor.Process ?? throw Invalid("process");
            if (process.Id != processId)
            {
                Reset();
                processId = process.Id;
            }

            if (runtime != null)
            {
                runtime.FlushCachedData();
                return;
            }

            if (DateTime.UtcNow < nextAttach) throw Invalid("runtime attach (retry pending)");
            nextAttach = DateTime.UtcNow.AddSeconds(15);
            target = DataTarget.AttachToProcess(process.Id, false);
            var clr = target.ClrVersions.FirstOrDefault() ?? throw Invalid("CLR version");
            runtime = clr.CreateRuntime();
            domain = runtime.AppDomains.FirstOrDefault() ?? throw Invalid("app domain");
        }

        private static ClrObject CurrentContext(ClrObject manager)
        {
            var items = List(Field(manager, "_contextInfo"));
            if (items.Count == 0) return default;
            var current = items[^1];
            var context = Field(current, "Context");
            var next = Text(Field(manager, "_nextContext"));
            if (context.IsNull || next.Length > 0 || !Field(manager, "_loadingThread").IsNull) return default;
            return context;
        }

        private static ClrObject Static(string module, string typeName, string field)
        {
            var type = Type(module, typeName);
            var value = type.GetStaticFieldByName(field) ?? throw Invalid(typeName + "." + field);
            return value.ReadObject(domain ?? throw Invalid("app domain"));
        }

        private static ClrType Type(string module, string typeName)
        {
            var clr = runtime ?? throw Invalid("runtime");
            foreach (var candidate in clr.EnumerateModules())
            {
                if (candidate.Name == null || !candidate.Name.EndsWith(module, StringComparison.OrdinalIgnoreCase)) continue;
                var type = candidate.GetTypeByName(typeName);
                if (type != null) return type;
            }
            throw Invalid("type " + typeName);
        }

        private static ClrObject Field(ClrObject obj, string name)
        {
            if (obj.IsNull || !obj.IsValid) return default;
            if (obj.Type?.GetFieldByName(name) == null) throw Invalid("field " + name);
            return obj.ReadObjectField(name);
        }

        private static T Value<T>(ClrObject obj, string name) where T : unmanaged
        {
            if (obj.IsNull || !obj.IsValid || obj.Type?.GetFieldByName(name) == null) throw Invalid("field " + name);
            return obj.ReadField<T>(name);
        }

        private static string Text(ClrObject value)
        {
            if (value.IsNull || !value.IsValid) return "";
            if (value.Type?.IsString != true) throw Invalid("string");
            return value.AsString(512) ?? "";
        }

        private static List<ClrObject> List(ClrObject list)
        {
            var result = new List<ClrObject>();
            if (list.IsNull || !list.IsValid) return result;
            int size = Value<int>(list, "_size");
            var items = Field(list, "_items");
            if (size < 0 || size > 100000 || items.IsNull) return result;
            var array = items.AsArray();
            if (size > array.Length) throw Invalid("list size");
            for (int i = 0; i < size; i++) result.Add(array.GetObjectValue(i));
            return result;
        }

        private static string Localised(ClrObject locId)
        {
            if (locId.IsNull || !locId.IsValid) return "";
            return English(Text(Field(locId, "_id")));
        }

        private static string English(string id)
        {
            if (id.Length == 0) return "";
            LoadEnglish();
            return english.TryGetValue(id, out var value) ? value : "";
        }

        private static void LoadEnglish()
        {
            var manager = Static("ParisEngine.dll", "Paris.Engine.Localisation.LocManager", "_singleton");
            var ids = Field(manager, "_locIDs");
            int count = ids.IsNull ? 0 : Value<int>(ids, "_size");
            if (ids.Address == localisationIds && count == localisationCount && english.Count > 0) return;

            int language = -1;
            foreach (var info in List(Field(manager, "_languageInfo")))
            {
                if (Text(Field(info, "Codename")) == "English") language = Value<int>(info, "Index");
            }

            var tables = List(Field(manager, "_strings"));
            if (language < 0 || language >= tables.Count) throw Invalid("English localisation");
            var keys = List(ids);
            var values = List(tables[language]);
            if (keys.Count != values.Count) throw Invalid("localisation table");

            english.Clear();
            for (int i = 0; i < keys.Count; i++)
            {
                var key = Text(keys[i]);
                if (key.Length > 0) english[key] = Text(values[i]);
            }
            localisationIds = ids.Address;
            localisationCount = count;
        }

        private static InvalidDataException Invalid(string field) => new("Scott Pilgrim EX: invalid " + field + ".");
    }
}
