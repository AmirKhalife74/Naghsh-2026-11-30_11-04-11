using Naghsh.Content;
using NUnit.Framework;

namespace Naghsh.Tests
{
    public sealed class ProductionLaunchTests
    {
        [SetUp, TearDown]
        public void ClearRequest() => ProductionLaunch.Clear();

        [TestCase(0)]
        [TestCase(3)]
        public void CheckingForDevelopmentDoesNotDiscardPlay(int requested)
        {
            ProductionLaunch.RequestLevel(requested);
            Assert.IsFalse(ProductionLaunch.ConsumeDevelopment(out _));
            Assert.IsTrue(ProductionLaunch.ConsumeLevel(out var level));
            Assert.AreEqual(requested, level);
            Assert.IsFalse(ProductionLaunch.HasRequest);
            Assert.IsFalse(ProductionLaunch.ConsumeLevel(out _));
        }

        [Test]
        public void CheckingForPlayDoesNotDiscardDevelopment()
        {
            ProductionLaunch.RequestDevelopment(8);
            Assert.IsFalse(ProductionLaunch.ConsumeLevel(out _));
            Assert.IsTrue(ProductionLaunch.ConsumeDevelopment(out var fixture));
            Assert.AreEqual(8, fixture);
            Assert.IsFalse(ProductionLaunch.ConsumeDevelopment(out _));
        }
    }
}
