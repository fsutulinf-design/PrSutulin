using Microsoft.VisualStudio.TestTools.UnitTesting;
using Stock;

namespace Tests;

[TestClass]
public class InventoryTests
{
    private readonly string file = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
    private readonly Account admin = Account.SignIn("admin", "1234")!;
    private readonly Account store = Account.SignIn("store", "2345")!;
    private readonly Account viewer = Account.SignIn("view", "3456")!;

    [TestCleanup]
    public void Cleanup() => File.Delete(file);

    [TestMethod]
    public void LoginAssignsRoles()
    {
        Assert.AreEqual(Role.Администратор, admin.Role);
        Assert.AreEqual(Role.Кладовщик, store.Role);
        Assert.AreEqual(Role.Наблюдатель, viewer.Role);
    }

    [TestMethod]
    public void WrongPasswordIsRejected() => Assert.IsNull(Account.SignIn("admin", "0000"));

    [TestMethod]
    public void IssueOnLastDayIsAllowed()
    {
        var stock = new Inventory(store);
        stock.Receive("Сыр", 10, Inventory.Today);
        stock.Issue(1, 4);
        Assert.AreEqual(6, stock.Batches.Single().Count);
        Assert.AreEqual(-4, stock.History.First().Change);
        Assert.AreEqual("store", stock.History.First().Login);
    }

    [TestMethod]
    public void CannotIssueMoreThanAvailable()
    {
        var stock = new Inventory(store);
        stock.Receive("Сыр", 2, Inventory.Today);
        Assert.ThrowsException<ArgumentException>(() => stock.Issue(1, 3));
        Assert.AreEqual(2, stock.Batches.Single().Count);
        Assert.AreEqual(1, stock.History.Count);
    }

    [DataTestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void InvalidQuantityIsRejected(int n)
    {
        var stock = new Inventory(admin);
        Assert.ThrowsException<ArgumentException>(() => stock.Receive("Рис", n, Inventory.Today));
        stock.Receive("Рис", 2, Inventory.Today);
        Assert.ThrowsException<ArgumentException>(() => stock.Issue(1, n));
    }

    [TestMethod]
    public void ExpiredReceiptIsRejected() =>
        Assert.ThrowsException<ArgumentException>(() =>
            new Inventory(store).Receive("Сыр", 5, Inventory.Today.AddDays(-1)));

    [TestMethod]
    public void CannotIssueExpiredBatch()
    {
        var stock = Inventory.OpenDemo(store, file);
        Assert.ThrowsException<InvalidOperationException>(() => stock.Issue(1, 1));
    }

    [TestMethod]
    public void ViewerCannotChangeStock()
    {
        var stock = Inventory.OpenDemo(viewer, file);
        Assert.ThrowsException<UnauthorizedAccessException>(() => stock.Receive("Рис", 1, Inventory.Today));
        Assert.ThrowsException<UnauthorizedAccessException>(() => stock.Issue(2, 1));
        Assert.ThrowsException<UnauthorizedAccessException>(() => stock.WriteOff());
    }

    [TestMethod]
    public void StorekeeperCannotWriteOff() =>
        Assert.ThrowsException<UnauthorizedAccessException>(() => new Inventory(store).WriteOff());

    [TestMethod]
    public void WriteOffAffectsOnlyExpiredStockOnce()
    {
        var stock = Inventory.OpenDemo(admin, file);
        stock.Receive("Молоко 3,2%", 1, Inventory.Today);
        Assert.AreEqual(12L, stock.WriteOff());
        Assert.AreEqual(0L, stock.WriteOff());
        Assert.AreEqual(0, stock.Batches[0].Count);
        Assert.AreEqual(28, stock.Batches[1].Count);
        Assert.AreEqual(1, stock.Batches.Last().Count);
        Assert.AreEqual(1, stock.History.Count(e => e.Action == "Списание"));
    }

    [TestMethod]
    public void DataSurvivesReopening()
    {
        var stock = new Inventory(store, file);
        stock.Receive("Рис", 7, Inventory.Today);
        stock.Issue(1, 2);
        var reopened = new Inventory(viewer, file);
        Assert.AreEqual(5, reopened.Batches.Single().Count);
        Assert.AreEqual(2, reopened.History.Count);
    }

    [TestMethod, Ignore]
    public void EmptyNameIsRejected() =>
        Assert.ThrowsException<ArgumentException>(() => new Inventory(admin).Receive(" ", 1, Inventory.Today));

    [TestMethod, Ignore]
    public void UnknownBatchIsRejected() =>
        Assert.ThrowsException<ArgumentException>(() => new Inventory(store).Issue(999, 1));
}
