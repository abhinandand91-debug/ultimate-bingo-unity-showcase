using System.Collections.Generic;
using Bingo.Core;
using NUnit.Framework;

namespace Bingo.Tests
{
    public class PowerUpInventoryTests
    {
        MemoryInventoryStore _store;
        PowerUpInventory _inventory;

        [SetUp]
        public void SetUp()
        {
            _store = new MemoryInventoryStore();
            _inventory = new PowerUpInventory(_store);
        }

        [Test]
        public void StartsEmpty() => Assert.AreEqual(0, _inventory.CountOf(PowerUpId.Freeze));

        [Test]
        public void GrantAndConsume()
        {
            Assert.IsTrue(_inventory.Grant(PowerUpId.Freeze, 3));
            Assert.AreEqual(3, _inventory.CountOf(PowerUpId.Freeze));
            Assert.IsTrue(_inventory.TryConsume(PowerUpId.Freeze));
            Assert.AreEqual(2, _inventory.CountOf(PowerUpId.Freeze));
        }

        [Test]
        public void CannotConsumeWhatIsNotOwned()
        {
            Assert.IsFalse(_inventory.TryConsume(PowerUpId.Shield));
            Assert.AreEqual(0, _inventory.CountOf(PowerUpId.Shield));
        }

        [Test]
        public void ARewardWithTheSameGrantId_PaysOnlyOnce()
        {
            Assert.IsTrue(_inventory.Grant(PowerUpId.Shield, 2, "level.0.firstclear"));
            Assert.IsFalse(_inventory.Grant(PowerUpId.Shield, 2, "level.0.firstclear"));
            Assert.AreEqual(2, _inventory.CountOf(PowerUpId.Shield));
        }

        [Test]
        public void TheGrantIsRememberedAfterARestart()
        {
            _inventory.Grant(PowerUpId.Shield, 2, "starter.v1.Shield");
            _inventory.TryConsume(PowerUpId.Shield);

            var reopened = new PowerUpInventory(_store);
            Assert.AreEqual(1, reopened.CountOf(PowerUpId.Shield));
            Assert.IsFalse(reopened.Grant(PowerUpId.Shield, 2, "starter.v1.Shield"), "the starter pack must not be paid twice");
            Assert.AreEqual(1, reopened.CountOf(PowerUpId.Shield));
        }

        [Test]
        public void GrantsWithoutAnId_AlwaysPay()
        {
            _inventory.Grant(PowerUpId.Compass, 1);
            _inventory.Grant(PowerUpId.Compass, 1);
            Assert.AreEqual(2, _inventory.CountOf(PowerUpId.Compass));
        }

        [Test]
        public void StacksAreCapped_AndAFullStackStillRemembersTheGrant()
        {
            _inventory.Grant(PowerUpId.Compass, 500);
            Assert.AreEqual(PowerUpInventory.MaxPerPowerUp, _inventory.CountOf(PowerUpId.Compass));
            Assert.IsFalse(_inventory.Grant(PowerUpId.Compass, 1, "x"), "nothing to add at the cap");
            _inventory.TryConsume(PowerUpId.Compass);
            Assert.IsFalse(_inventory.Grant(PowerUpId.Compass, 1, "x"), "the id was already used");
        }

        [Test]
        public void NonPositiveAmounts_AreIgnored()
        {
            Assert.IsFalse(_inventory.Grant(PowerUpId.Freeze, 0));
            Assert.IsFalse(_inventory.Grant(PowerUpId.Freeze, -3));
            Assert.AreEqual(0, _inventory.CountOf(PowerUpId.Freeze));
        }

        [Test]
        public void ChangedIsRaisedWithTheNewCount()
        {
            var seen = new List<(PowerUpId, int)>();
            _inventory.Changed += (id, n) => seen.Add((id, n));
            _inventory.Grant(PowerUpId.Freeze, 2);
            _inventory.TryConsume(PowerUpId.Freeze);
            CollectionAssert.AreEqual(new[] { (PowerUpId.Freeze, 2), (PowerUpId.Freeze, 1) }, seen);
        }

        [Test]
        public void ASaveFromANewerVersion_IsReadButNeverOverwritten()
        {
            _store.Data = "version=99\ncount=Freeze:5\ngrant=future.thing\n";
            var inventory = new PowerUpInventory(_store);

            Assert.AreEqual(5, inventory.CountOf(PowerUpId.Freeze));
            inventory.Grant(PowerUpId.Freeze, 1);
            inventory.TryConsume(PowerUpId.Freeze);
            Assert.AreEqual("version=99\ncount=Freeze:5\ngrant=future.thing\n", _store.Data);
        }

        [Test]
        public void DamagedOrOddSaves_AreSurvived()
        {
            _store.Data = "garbage\nversion=1\ncount=Nope:3\ncount=Freeze:abc\ncount=Shield:-4\ncount=Compass:1000\n=\ngrant=\n";
            var inventory = new PowerUpInventory(_store);

            Assert.AreEqual(0, inventory.CountOf(PowerUpId.Freeze));
            Assert.AreEqual(0, inventory.CountOf(PowerUpId.Shield));
            Assert.AreEqual(PowerUpInventory.MaxPerPowerUp, inventory.CountOf(PowerUpId.Compass));
        }
    }
}
