using System.Linq;
using Bingo.Core;
using Bingo.Core.Events;
using NUnit.Framework;

namespace Bingo.Tests
{
    public class PowerUpControllerInventoryTests
    {
        static PowerUpSettings AutoMark() => new PowerUpSettings { id = PowerUpId.AutoMark, cooldownSeconds = 0f, usesPerGame = 1 };

        static PowerUpController Controller(IBingoSession s, EventLog log, IPowerUpInventory inventory) =>
            new PowerUpController(s, log, new[] { AutoMark() }, PowerUpCatalog.CreateDefault(), inventory);

        [Test]
        public void AUse_SpendsOneOwnedCharge_AndTheOldPerGameLimitIsIgnored()
        {
            var log = new EventLog();
            var inventory = new PowerUpInventory(new MemoryInventoryStore());
            inventory.Grant(PowerUpId.AutoMark, 3);
            var session = Cards.Session(log, 1, 2, 3, 4);
            var controller = Controller(session, log, inventory);
            session.Start();

            Assert.IsTrue(controller.TryUse(PowerUpId.AutoMark));
            Assert.AreEqual(2, inventory.CountOf(PowerUpId.AutoMark));
            Assert.AreEqual(2, controller.StatusAt(0).UsesLeft, "the badge shows owned charges");

            session.Tick(Cards.Interval + 0.01f);
            Assert.IsTrue(controller.TryUse(PowerUpId.AutoMark), "usesPerGame = 1 must not stop a second use");
            Assert.AreEqual(1, inventory.CountOf(PowerUpId.AutoMark));
        }

        [Test]
        public void AnActivationThatCannotWork_SpendsNothing()
        {
            var log = new EventLog();
            var inventory = new PowerUpInventory(new MemoryInventoryStore());
            inventory.Grant(PowerUpId.AutoMark, 1);
            var session = Cards.Session(log, 70);                       // nothing on the card is called
            var controller = Controller(session, log, inventory);
            session.Start();

            Assert.IsFalse(controller.TryUse(PowerUpId.AutoMark));
            Assert.AreEqual(1, inventory.CountOf(PowerUpId.AutoMark));
            Assert.AreEqual(0, log.Count<PowerUpUsed>());
        }

        [Test]
        public void WithNoCharges_NothingHappens_AndThePlayerIsToldWhy()
        {
            var log = new EventLog();
            var inventory = new PowerUpInventory(new MemoryInventoryStore());
            var session = Cards.Session(log, 1, 2);
            var controller = Controller(session, log, inventory);
            session.Start();

            Assert.IsFalse(controller.TryUse(PowerUpId.AutoMark));
            Assert.AreEqual(0, log.Count<PowerUpUsed>());
            Assert.IsTrue(log.Last<PowerUpDenied>().OutOfCharges);
            Assert.AreEqual(PowerUpId.AutoMark, log.Last<PowerUpDenied>().Id);
        }

        [Test]
        public void ACooldownDenial_IsNotReportedAsOutOfCharges()
        {
            var log = new EventLog();
            var inventory = new PowerUpInventory(new MemoryInventoryStore());
            inventory.Grant(PowerUpId.AutoMark, 5);
            var session = Cards.Session(log, 1, 2, 3);
            var controller = new PowerUpController(session, log,
                new[] { new PowerUpSettings { id = PowerUpId.AutoMark, cooldownSeconds = 30f } }, PowerUpCatalog.CreateDefault(), inventory);
            session.Start();

            Assert.IsTrue(controller.TryUse(PowerUpId.AutoMark));
            Assert.IsFalse(controller.TryUse(PowerUpId.AutoMark));
            Assert.AreEqual(0, log.Count<PowerUpDenied>());
        }

        [Test]
        public void WithoutAnInventory_TheOldPerGameUsesStillApply()
        {
            var log = new EventLog();
            var session = Cards.Session(log, 1, 2, 3);
            var controller = Controller(session, log, null);
            session.Start();
            Assert.IsTrue(controller.TryUse(PowerUpId.AutoMark));
            session.Tick(Cards.Interval + 0.01f);
            Assert.IsFalse(controller.TryUse(PowerUpId.AutoMark));
        }
    }
}
