namespace MultiPresence.Models.SOTC;

internal sealed record GameSnapshot(
    string State,
    string Location,
    int? Colossi,
    string Progress,
    string Difficulty,
    string PlayTime,
    string SubTitle,
    string Detail,
    string TitleId);
