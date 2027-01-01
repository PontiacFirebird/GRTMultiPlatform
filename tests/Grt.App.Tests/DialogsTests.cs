// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using Grt.App.Services;
using Xunit;

namespace Grt.App.Tests;

public sealed class DialogsTests
{
    [Fact]
    public void ImportFilter_UpperCaseCsv_AndAllFiles()
    {
        // Linux pickers match case-sensitively: MagnetoSpeed writes "09-28-2023.CSV".
        Assert.Equal(["*.csv", "*.CSV"], Dialogs.ImportFilter[0].Patterns);
        Assert.Equal(["*"], Dialogs.ImportFilter[1].Patterns);
        Assert.Equal("All files", Dialogs.ImportFilter[1].Name);
    }

    [Fact]
    public void XlsxImportFilter_CsvXlsAndXlsxBothCases_AndAllFiles()
    {
        Assert.Equal(["*.csv", "*.CSV", "*.xls", "*.XLS", "*.xlsx", "*.XLSX"], Dialogs.XlsxImportFilter[0].Patterns);
        Assert.Equal("CSV or Excel File", Dialogs.XlsxImportFilter[0].Name);
        Assert.Equal(["*"], Dialogs.XlsxImportFilter[1].Patterns);
    }

    [Fact]
    public void ImportFilters_PtcAndGrtraceBothCases_AsGrtNamesThem()
    {
        var ptc = Dialogs.ImportFilters(ImportFileKind.PressureTrace);
        Assert.Equal(["*.ptc", "*.PTC"], ptc[0].Patterns);
        Assert.Equal("PressureTrace II File", ptc[0].Name);
        Assert.Equal(["*"], ptc[1].Patterns);
        var grtrace = Dialogs.ImportFilters(ImportFileKind.GRTrace);
        Assert.Equal(["*.grtrace", "*.GRTRACE"], grtrace[0].Patterns);
        Assert.Equal("GRTrace File", grtrace[0].Name);
        Assert.Same(Dialogs.ImportFilter, Dialogs.ImportFilters(ImportFileKind.Csv));
        Assert.Same(Dialogs.XlsxImportFilter, Dialogs.ImportFilters(ImportFileKind.Excel));
    }

    static readonly Avalonia.Platform.Storage.FilePickerFileType Load = new("GRT Load") { Patterns = ["*.grtload"] };

    // Save as offered one "load" type holding both names, so the Mac's File format menu kept every save .grtload.
    [Theory]
    [InlineData("308 Win.grtload", "grtload", ".grtload", ".gmpload")]
    [InlineData("308 Win.gmpload", "gmpload", ".gmpload", ".grtload")]
    [InlineData("308 Win.GMPLOAD", "gmpload", ".gmpload", ".grtload")]
    [InlineData("308 Win", "grtload", ".grtload", ".gmpload")]
    public void SaveLoad_OneFileTypePerExtension_TheNamesOwnFirst(string suggested, string defaultExt, string first, string second)
    {
        var (choices, ext) = Dialogs.LoadSaveChoices(suggested);
        Assert.Equal(defaultExt, ext);
        Assert.Equal([["*" + first], ["*" + second]], choices.Select(c => c.Patterns!.ToArray()));
        Assert.Equal(Strings.Format("FileType_LoadAs", first), choices[0].Name);
        // a name the user types with the other extension keeps it
        Assert.Equal("/l/a" + second, Dialogs.WithExtension("/l/a" + second, ext, choices));
    }

    [Fact]
    public void GunNoMatch_Buttons_UpdateFirst_OnlyWhenASavedGunHasTheName()
    {
        Assert.Equal([GunNoMatchChoice.AddToDb, GunNoMatchChoice.Select, GunNoMatchChoice.Cancel], Dialogs.GunNoMatchChoices(true, false));
        Assert.Equal([GunNoMatchChoice.AddToDb, GunNoMatchChoice.Cancel], Dialogs.GunNoMatchChoices(false, false));
        Assert.Equal([GunNoMatchChoice.Update, GunNoMatchChoice.AddToDb, GunNoMatchChoice.Select, GunNoMatchChoice.Cancel],
            Dialogs.GunNoMatchChoices(true, true));
    }

    [Fact]
    public void SavedName_WithNoExtension_GetsTheFileTypesExtension()
    {
        // The Linux pickers ignore DefaultExtension, so a load was saved as "308 Win" and could not be opened again
        Assert.Equal("/l/308 Win.grtload", Dialogs.WithExtension("/l/308 Win", "grtload", [Load]));
        // a period in the name is not an extension
        Assert.Equal("/l/308 Win 42.5gr.grtload", Dialogs.WithExtension("/l/308 Win 42.5gr", "grtload", [Load]));
        // one the picker (or the user) already gave is kept, in any case
        Assert.Equal("/l/308 Win.grtload", Dialogs.WithExtension("/l/308 Win.grtload", "grtload", [Load]));
        Assert.Equal("/l/308 Win.GRTLOAD", Dialogs.WithExtension("/l/308 Win.GRTLOAD", "grtload", [Load]));
        // the load type takes either name: a typed .gmpload stays, no name gets .grtload
        Assert.Equal("/l/308 Win.gmpload", Dialogs.WithExtension("/l/308 Win.gmpload", "grtload", [Dialogs.GrtLoad]));
        Assert.Equal("/l/308 Win.grtload", Dialogs.WithExtension("/l/308 Win", "grtload", [Dialogs.GrtLoad]));
        // a dotted DefaultExtension (".colortheme") and a second file type (JPEG beside PNG)
        Assert.Equal("/t/Dark.colortheme", Dialogs.WithExtension("/t/Dark", ".colortheme", [new("Theme") { Patterns = ["*.colortheme"] }]));
        Assert.Equal("/p/chart.jpg", Dialogs.WithExtension("/p/chart.jpg", "png", [new("PNG") { Patterns = ["*.png"] }, new("JPEG") { Patterns = ["*.jpg"] }]));
        Assert.Equal("/p/chart.png", Dialogs.WithExtension("/p/chart", "png", [new("PNG") { Patterns = ["*.png"] }, new("JPEG") { Patterns = ["*.jpg"] }]));
        // "All files": any extension is kept, none gets the default; no default leaves the name alone
        Assert.Equal("/g/notes.doc", Dialogs.WithExtension("/g/notes.doc", "txt", [new("All") { Patterns = ["*"] }]));
        Assert.Equal("/g/notes.txt", Dialogs.WithExtension("/g/notes", "txt", [new("All") { Patterns = ["*"] }]));
        Assert.Equal("/g/notes", Dialogs.WithExtension("/g/notes", null, [new("All") { Patterns = ["*"] }]));
    }

    [Fact]
    public void ChosenExtension_TakesTheChosenTypesExtension()
    {
        // Picking "GMP load" in the picker must save .gmpload, not the default .grtload.
        Assert.Equal("gmpload", Dialogs.ChosenExtension(new("GMP load") { Patterns = ["*.gmpload", "*.GMPLOAD"] }));
        Assert.Equal("grtload", Dialogs.ChosenExtension(Load));
        Assert.Null(Dialogs.ChosenExtension(new("All files") { Patterns = ["*"] }));
        Assert.Null(Dialogs.ChosenExtension(new("Odd") { Patterns = ["*.*"] }));
        Assert.Null(Dialogs.ChosenExtension(null));
    }

    [Fact]
    public void AddedOverExisting_OnlyWhenWeAddedTheExtensionAndTheFileIsThere()
    {
        // The picker asks "Replace?" only for the name as typed; "308 Win" saved as "308 Win.grtload" over a
        // load that is already there would replace it silently.
        var dir = Directory.CreateTempSubdirectory("gmp-saveas-");
        try
        {
            var typed = Path.Combine(dir.FullName, "308 Win");
            var full = typed + ".grtload";
            Assert.False(Dialogs.AddedOverExisting(typed, full));
            File.WriteAllText(full, "x");
            Assert.True(Dialogs.AddedOverExisting(typed, full));
            Assert.False(Dialogs.AddedOverExisting(full, full)); // typed with the extension: the picker asked
        }
        finally { dir.Delete(true); }
    }
}
