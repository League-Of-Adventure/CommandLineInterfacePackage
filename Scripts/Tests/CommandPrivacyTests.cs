using Cysharp.Threading.Tasks;
using Louis.CustomPackages.CommandLineInterface.Core;
using NUnit.Framework;
using System;

public class CommandPrivacyTests {
    CommandRegistry Registry() {
        var registry = new CommandRegistry();
        registry.RegisterCommand("provisionKiosk",
            new CommandSchema().Required<string>("token", 0).WithSensitiveArguments(),
            (args, token) => UniTask.CompletedTask);
        return registry;
    }

    [TestCase("provisionKiosk fake-secret")]
    [TestCase("PROVISIONKIOSK fake-secret")]
    [TestCase("  provisionKiosk \"unterminated-fake-secret")]
    [TestCase("runRepeated \"provisionKiosk fake-secret\"")]
    public void SensitiveInputIsExcludedEvenWhenMalformedOrNested(string input) {
        Assert.IsTrue(CommandPrivacy.IsSensitive(input, Registry()));
        StringAssert.DoesNotContain("fake-secret",
            CommandPrivacy.Error(input, Registry(), new Exception("fake-secret")));
    }

    [Test]
    public void OrdinaryCommandsRetainDiagnostics() {
        var registry = Registry();
        Assert.IsFalse(CommandPrivacy.IsSensitive("volume 50", registry));
        StringAssert.Contains("ordinary error",
            CommandPrivacy.Error("volume 50", registry, new Exception("ordinary error")));
    }

    [Test]
    public void ProvisionTokenBindsWithoutModification() {
        var compiler = new CommandCompiler(Registry());
        var command = compiler.CreateCommand("provisionKiosk fake-id.fake-secret");
        Assert.AreEqual("fake-id.fake-secret", command.BoundArgs.Get<string>("token"));
    }
}
