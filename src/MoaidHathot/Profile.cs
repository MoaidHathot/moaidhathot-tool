namespace MoaidHathot;

// The profile is deliberately local: launching the card never needs a network request.
internal static class Profile
{
    public const string Name = "Moaid Hathot";
    public const string Title = "Principal Software Engineer";
    public const string Company = "Microsoft";
    public const string Location = "Seattle";
    public const string GitHub = "https://github.com/MoaidHathot";
    public const string Website = "https://moaid.codes";
    public const string LinkedIn = "https://www.linkedin.com/in/moaid-hathot/";
    public const string PortraitSource = "https://avatars.githubusercontent.com/u/8770486?v=4";
    public const string Tagline = "Engineer. Builder. Speaker.";
    public const string Bio = "Principal Software Engineer at Microsoft, former Azure MVP, instructor, and public speaker. "
        + "An advocate for software craftsmanship and clean code; co-founder of the Code.Digest() meetup community.";
    public static readonly string[] Interests = [".NET", "C#", "Cloud", "AI"];
    public static readonly string[] Highlights = ["Former Azure MVP", "Instructor", "Public speaker", "Code.Digest() co-founder"];
    public static readonly ProfileLink[] Links =
    [
        new("GITHUB", 'G', GitHub, GitHub, InputAction.GitHub),
        new("WEBSITE", 'W', Website, Website, InputAction.Website),
        new("LINKEDIN", 'L', LinkedIn, "in/moaid-hathot", InputAction.LinkedIn)
    ];
    public static readonly ProfileProject[] Projects =
    [
        new("Dumpify", "Rich .Dump() output for .NET console applications.", "https://github.com/MoaidHathot/Dumpify"),
        new("Zakira.Imprint", "Ship AI skills, instructions, and MCP configuration with NuGet packages.",
            "https://github.com/MoaidHathot/Zakira.Imprint")
    ];

    public static string PlainText => $"""
        {Name}
        {Title} @{Company}
        Location: {Location}
        {Tagline}
        {Bio}
        Interests: {string.Join(", ", Interests)}
        GitHub: {GitHub}
        Website: {Website}
        LinkedIn: {LinkedIn}
        Portrait: {PortraitSource}

        Open source:
        {string.Join(Environment.NewLine, Projects.Select(p => $"{p.Name}: {p.Description} {p.Url}"))}
        """;
}

internal sealed record ProfileLink(string Label, char Key, string Url, string Display, InputAction Action);
internal sealed record ProfileProject(string Name, string Description, string Url);
