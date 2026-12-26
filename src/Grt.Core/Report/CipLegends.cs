// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

namespace Grt.Core.Report;

/// <summary>A tester's two symbol legends for the CIP cartridge and chamber drawings as built-in, read-only report
/// designs (Duplicate makes an editable copy). Same rows as the English report pages <c>report:cartridge_drawing</c>
/// and <c>report:chamber_drawing</c>, which stay as they are for people used to them. Every section has the same
/// symbol and meaning widths, so the columns line up from top to bottom (no ragged right edge).</summary>
public static class CipLegends
{
    public const string CartridgeName = "CIP Cartridge Legend";
    public const string ChamberName = "CIP Chamber Legend";
    /// <summary>The symbol column's and the meaning column's width, in percent of the page, in every section.</summary>
    public const int SymbolWidth = 15, MeaningWidth = 85;

    sealed record Row(string Symbol, string Meaning);
    sealed record Group(string Heading, Row[] Rows);

    public static ReportDesign Cartridge() => Design(CartridgeName, CartridgeGroups);
    public static ReportDesign Chamber() => Design(ChamberName, ChamberGroups);

    static ReportDesign Design(string name, Group[] groups) => new()
    {
        Name = name,
        Sections = groups.Select(g => new ReportSection
        {
            Heading = g.Heading, Columns = 1, LabelWidth = SymbolWidth, ValueWidth = MeaningWidth,
            Items = g.Rows.Select(r => new ReportItem { Key = ReportItem.TextKey, Label = r.Symbol, Text = r.Meaning }).ToList(),
        }).ToList(),
    };

    static readonly Group[] CartridgeGroups =
    [
        new("Lengths (measured from the case head)",
        [
            new("L1", "Position of diameter **//P2//**"),
            new("L2", "Position of the neck diameter **//H1//**"),
            new("L3", "Case length, head to mouth"),
            new("L4", "Position of bullet diameter **//G2//**"),
            new("L5", "Position of bullet diameter **//F//**"),
            new("L6", "Cartridge overall length"),
        ]),
        new("Head and rim",
        [
            new("R1", "Rim diameter"),
            new("R", "Thickness of the rim"),
            new("E", "Thickness of the case head"),
            new("R3", "Diameter of the belt"),
            new("E1", "Diameter at the bottom of the extraction groove"),
            new("emin", "Minimum groove width"),
            new("δ", "Half the groove's opening angle (the flank running from **//E1//** out to **//P1//**)"),
            new("f", "How tall the rim chamfer is"),
            new("β", "Slope of the rim chamfer"),
        ]),
        new("Body",
        [
            new("P1", "Body diameter just past the rim, before the groove is cut, at distance **//E//** from the head"),
            new("P2", "Body diameter where the shoulder begins, at distance **//L1//**"),
        ]),
        new("Shoulder",
        [
            new("α", "Shoulder angle"),
            new("S", "Distance from the head to the top of the shoulder"),
            new("r1min", "Smallest radius where the body runs into the shoulder, at the end of **//P2//**"),
            new("r2", "Radius where the shoulder runs into the neck"),
        ]),
        new("Neck",
        [
            new("H1", "Neck diameter at distance **//L2//**"),
            new("H2", "Diameter at the case mouth, at distance **//L3//**"),
        ]),
        new("Bullet",
        [
            new("F", "Bullet width taken **//L5//** from the head"),
            new("G1", "Bullet width where it enters the case mouth"),
            new("G2", "Bullet width taken **//L4//** from the head"),
        ]),
        new("Pressure and energy limits",
        [
            new("Pmax", "Highest permitted mean pressure"),
            new("PK", "Highest permitted single-shot pressure, **//Pmax + 15%//**"),
            new("PE", "Mean pressure at the test (proof) load, **//Pmax + 25%//**"),
            new("EE", "Lowest energy at the proof load, in joules"),
            new("M", "Where the pressure-sensor hole is drilled in the case of a test barrel"),
        ]),
    ];

    static readonly Group[] ChamberGroups =
    [
        new("Bore",
        [
            new("F", "Bore diameter measured across the lands"),
            new("Z", "Bore diameter measured across the grooves"),
        ]),
        new("Chamber lengths",
        [
            new("L1", "Chamber depth at which diameter **//P2//** applies"),
            new("L2", "Chamber depth at which diameter **//H1//** applies"),
            new("L3", "Chamber depth at which diameter **//H2//** applies"),
        ]),
        new("Breech end",
        [
            new("R", "Distance from the breech face back to the rear edge of the barrel"),
            new("R1", "Breech recess diameter"),
            new("R2", "Breech recess depth"),
            new("r", "Radius blending into the chamber mouth"),
            new("R3", "Diameter ahead of the recess, for belted cartridges"),
        ]),
        new("Body of the chamber",
        [
            new("E", "Distance from the breech face to the chamber entrance"),
            new("P1", "Chamber diameter at its entrance, or at distance **//E//**"),
            new("P2", "Chamber diameter where the shoulder cone starts, at distance **//L1//**"),
        ]),
        new("Shoulder cone",
        [
            new("α", "Cone angle"),
            new("S", "Distance to the point where the cone ends"),
            new("r1max", "Largest radius at the end of diameter **//P2//**"),
            new("r2", "Radius where the cone meets the neck section"),
        ]),
        new("Neck section",
        [
            new("H1", "Diameter where the neck section starts (depth **//L2//**)"),
            new("H2", "Diameter at the far end of the neck section (depth **//L3//**)"),
        ]),
        new("Throat",
        [
            new("G1", "Diameter where the throat starts"),
            new("α1", "Angle of the step from **//H2//** down to **//G1//**"),
            new("h", "Axial run of that step, **//H2//** to **//G1//**, at angle **//α1//**"),
            new("s", "Axial run from **//H2//** to the point where diameter **//G1//** begins (freebore length)"),
            new("G", "Axial run from **//H2//** to **//F//**"),
            new("i", "Half-angle of the throat's taper"),
        ]),
        new("Rifling",
        [
            new("N", "How many grooves"),
            new("b", "Width of one groove"),
            new("Q", "Usable cross-section of the bore"),
            new("u", "Length of one full twist"),
        ]),
    ];
}
