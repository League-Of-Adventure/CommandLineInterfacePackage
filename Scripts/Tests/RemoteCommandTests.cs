using Cysharp.Threading.Tasks;
using Louis.CustomPackages.CommandLineInterface.Core;
using NUnit.Framework;
using com.Louis.CommandLineInterface.Commands;

public class RemoteCommandTests {
    [Test] public void RepeatedRemoteCommandCannotInvokeLocalOnlyChild() {
        int calls=0;var registry=new CommandRegistry();var compiler=new CommandCompiler(registry);
        registry.RegisterCommand("local",new CommandSchema().WithLocalOnly().ExecutesImmediately(true),
            (args,ct)=>{calls++;return UniTask.CompletedTask;});
        using var handler=new CommandHandler(null,registry,compiler);
        using var repeated=new RunRepeatedCommand(registry,compiler,handler);repeated.Initialize();
        // Immediate wrapper execution exercises the nested call without starting a player-loop queue.
        registry.Schemas["runRepeated"].ExecutesImmediately(true);
        Assert.IsTrue(handler.TryPushRemoteCommand("runRepeated \"local\" 1"));
        Assert.AreEqual(0,calls);
    }
    [TestCase("provisionKiosk secret")]
    [TestCase("PROVISIONKIOSK secret")]
    [TestCase("provisionKiosk \"unterminated")]
    public void LocalOnlyIsRejectedAtNetworkBoundaryWithoutExecution(string raw) {
        int calls=0;var registry=new CommandRegistry();
        registry.RegisterCommand("provisionKiosk",new CommandSchema().WithLocalOnly().Required<string>("token",0).ExecutesImmediately(true),
            (args,ct)=>{calls++;return UniTask.CompletedTask;});
        using var handler=new CommandHandler(null,registry,new CommandCompiler(registry));
        Assert.IsFalse(handler.TryPushRemoteCommand(raw));
        Assert.IsFalse(handler.TryPushRemoteCommand("provisionKiosk",new[]{"secret"}));
        Assert.AreEqual(0,calls);
        handler.PushCommand("provisionKiosk secret");Assert.AreEqual(1,calls);
    }
    [Test] public void AllowedCommandKeepsRemoteOriginAndUnknownCommandsFailClosed() {
        bool remote=false;var registry=new CommandRegistry();
        registry.RegisterCommand("echo",new CommandSchema().ExecutesImmediately(true),
            (args,ct)=>{remote=args.IsRemote;return UniTask.CompletedTask;});
        using var handler=new CommandHandler(null,registry,new CommandCompiler(registry));
        Assert.IsTrue(handler.TryPushRemoteCommand("echo"));Assert.IsTrue(remote);
        Assert.IsFalse(handler.TryPushRemoteCommand("unregistered secret"));
    }
    [Test] public void ExecutionRechecksLocalOnlyEvenForPreviouslyCompiledCommand() {
        int calls=0;var registry=new CommandRegistry();var schema=new CommandSchema().ExecutesImmediately(true);
        registry.RegisterCommand("test",schema,(args,ct)=>{calls++;return UniTask.CompletedTask;});
        var compiler=new CommandCompiler(registry);var command=compiler.CreateCommand("test");command.MarkRemote();
        schema.WithLocalOnly();
        using var handler=new CommandHandler(null,registry,compiler);handler.PushCommand(command);
        Assert.AreEqual(0,calls);
    }
}
