using System.Linq;
using Bingo.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    public class PowerUpLoadoutTests
    {
        MemoryLoadoutStore _store;

        [SetUp]
        public void SetUp() => _store = new MemoryLoadoutStore();

        [Test]
        public void FirstRun_StartsFromTheDefaults_CutToTheSlotLimit()
        {
            var loadout = new PowerUpLoadout(_store, 3, new[] { PowerUpId.Freeze, PowerUpId.Shield, PowerUpId.FreeDaub, PowerUpId.ExtraTime });
            CollectionAssert.AreEqual(new[] { PowerUpId.Freeze, PowerUpId.Shield, PowerUpId.FreeDaub }, loadout.Equipped.ToArray());
        }

        [Test]
        public void EquipAndUnequip_RespectTheLimit_AndAreRemembered()
        {
            var loadout = new PowerUpLoadout(_store, 2);
            Assert.IsTrue(loadout.TryEquip(PowerUpId.Freeze));
            Assert.IsTrue(loadout.TryEquip(PowerUpId.Shield));
            Assert.IsFalse(loadout.TryEquip(PowerUpId.Compass), "the slots are full");
            Assert.IsFalse(loadout.TryEquip(PowerUpId.Shield), "already equipped");

            var reopened = new PowerUpLoadout(_store, 2, new[] { PowerUpId.AutoMark });
            CollectionAssert.AreEqual(new[] { PowerUpId.Freeze, PowerUpId.Shield }, reopened.Equipped.ToArray(), "a saved choice beats the defaults");

            Assert.IsTrue(reopened.Unequip(PowerUpId.Freeze));
            Assert.IsFalse(reopened.Unequip(PowerUpId.Freeze));
            CollectionAssert.AreEqual(new[] { PowerUpId.Shield }, new PowerUpLoadout(_store, 2).Equipped.ToArray());
        }

        [Test]
        public void AnEmptySavedLoadout_IsKept_NotRefilledWithDefaults()
        {
            var loadout = new PowerUpLoadout(_store, 3, new[] { PowerUpId.Freeze });
            loadout.Unequip(PowerUpId.Freeze);                 // player removed everything
            loadout.TryEquip(PowerUpId.Shield);
            loadout.Unequip(PowerUpId.Shield);

            Assert.IsEmpty(new PowerUpLoadout(_store, 3, new[] { PowerUpId.Freeze }).Equipped.ToArray());
        }

        [Test]
        public void DamagedSaves_AreSurvived()
        {
            _store.Data = "oops\nslot=Nope\nslot=Freeze\nslot=Freeze\nslot=Shield\nslot=Compass\n=\n";
            var loadout = new PowerUpLoadout(_store, 2);
            CollectionAssert.AreEqual(new[] { PowerUpId.Freeze, PowerUpId.Shield }, loadout.Equipped.ToArray());
        }

        [Test]
        public void Changed_IsRaisedOnEveryChange()
        {
            var loadout = new PowerUpLoadout(_store, 2);
            int changes = 0;
            loadout.Changed += () => changes++;
            loadout.TryEquip(PowerUpId.Freeze);
            loadout.TryEquip(PowerUpId.Freeze);            // no change
            loadout.Unequip(PowerUpId.Freeze);
            Assert.AreEqual(2, changes);
        }
    }
}
