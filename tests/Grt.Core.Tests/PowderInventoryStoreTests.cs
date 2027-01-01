// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using Xunit;

namespace Grt.Core.Tests;

/// <summary>Parametric powder search's saved inventories (powder-inventories.json).</summary>
public sealed class PowderInventoryStoreTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    string FilePath => Path.Combine(_dir, "powder-inventories.json");
    PowderInventoryStore Load() => PowderInventoryStore.Load(FilePath, "Mine");

    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    static readonly InventoryPowder Varget = new("Hodgdon", "Varget", "2021-05-12"), Own = new("Hodgdon", "Varget", "", true);

    static PowderRow Row(string maker, string name, string lot, bool user = false) => new(new(maker, name, lot, 1, 1, 1), user, _ => "");

    [Fact]
    public void NoFile_OneEmptyInventory_NothingWritten()
    {
        var s = Load();
        Assert.Equal("Mine", Assert.Single(s.All).Name);
        Assert.Equal("Mine", s.Selected);
        Assert.False(File.Exists(FilePath));
    }

    [Fact]
    public void EachChange_IsInTheFileAtOnce()
    {
        var s = Load();
        int changed = 0;
        s.Changed += () => changed++;
        s.Put(new("Mine", [Varget, Own]));
        s.Put(new("Pistol", []));
        Assert.Equal(("Pistol", 2), (Load().Selected, Load().All.Count));
        s.Select("mine");
        Assert.Equal("Mine", Load().Selected);
        Assert.Equal([Varget, Own], Load().Find("MINE")!.Powders);
        s.Rename("Mine", "Rifle");
        Assert.Equal("Rifle", Load().Selected);
        s.Delete("Rifle");
        Assert.Equal("Pistol", Assert.Single(Load().All).Name);
        s.Delete("Pistol");
        Assert.Equal("Mine", Assert.Single(Load().All).Name);   // never none
        Assert.Equal(6, changed);
    }

    [Fact]
    public void FreeName_CountsUp()
    {
        var s = Load();
        Assert.Equal("Other", s.FreeName("Other"));
        s.Put(new("Mine (2)", []));
        Assert.Equal("mine (3)", s.FreeName("mine"));
    }

    [Fact]
    public void DamagedFile_IsKeptAsBad()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(FilePath, "{ no");
        Assert.Empty(Assert.Single(Load().All).Powders);
        Assert.Equal("{ no", File.ReadAllText(FilePath + ".bad"));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"Inventories\":[null,{\"Name\":\" \"},{\"Name\":\"Mine\"},{\"Name\":\"mine\",\"Powders\":[null,{\"Maker\":\"x\"}]}]}")]
    public void HandEditedFile_LosesOnlyWhatIsWrong(string text)
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(FilePath, text);
        Assert.Equal("Mine", Assert.Single(Load().All).Name);
    }

    /// <summary>A file locked at the start is read before the first change, so the change does not wipe it.</summary>
    [Fact]
    public void FileLockedAtTheStart_IsNotOverwritten()
    {
        Load().Put(new("Rifle", [Varget]));
        PowderInventoryStore s;
        using (new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.None)) s = Load();
        Assert.Empty(Assert.Single(s.All).Powders);
        s.Put(new("Pistol", []));
        Assert.Equal(["Mine", "Pistol", "Rifle"], new[] { "Mine" }.Concat(Load().All.Select(i => i.Name)).Distinct());
        Assert.Equal([Varget], Load().Find("Rifle")!.Powders);
    }

    [Fact]
    public void AChangeThatCannotBeWritten_ChangesNothing()
    {
        File.WriteAllText(_dir, "");   // a file where the folder should be
        try
        {
            var s = Load();
            Assert.ThrowsAny<IOException>(() => s.Put(new("Rifle", [Varget])));
            Assert.Equal("Mine", Assert.Single(s.All).Name);
        }
        finally { File.Delete(_dir); }
    }

    [Fact]
    public void FindIn_TheSameSourceFirst_ElseTheOther()
    {
        var db = Row("Hodgdon", "Varget", "");
        var user = Row("Hodgdon", "Varget", "", true);
        Assert.Same(user, Own.FindIn([db, user]));
        Assert.Same(db, Own.FindIn([db]));
        Assert.Null(Varget.FindIn([db, user]));
    }
}
