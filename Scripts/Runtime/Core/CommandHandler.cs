using Cysharp.Threading.Tasks;
using Louis.CustomPackages.CommandLineInterface.Core.Exceptions;
using Louis.CustomPackages.CommandLineInterface.Logging;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using UnityEngine;
using VContainer.Unity;
using ILogDispatcher = Louis.CustomPackages.CommandLineInterface.Logging.ILogDispatcher;
using LogDispatcher = Louis.CustomPackages.CommandLineInterface.Logging.LogDispatcher;
[assembly: InternalsVisibleTo("com.Louis.CommandLineInterface.Tests")]

namespace Louis.CustomPackages.CommandLineInterface.Core {
    [AddComponentMenu("Command Line Interface/Command Handler")]
    [RequireComponent(typeof(LogDispatcher))]
    [RequireComponent(typeof(CommandRegistry))]
    [RequireComponent(typeof(CommandCompiler))]
    public class CommandHandler : ICommandHandler, IRemoteCommandHandler, IInitializable, IDisposable {
        CancellationTokenSource _cts = new();
        readonly Queue<Command> _commandQueue = new();
        readonly ICommandEntryRegistry _registry;
        readonly ICommandCompiler _compiler;

        public CommandHandler(ILogDispatcher logger, ICommandEntryRegistry registry, ICommandCompiler compiler) {
            _registry = registry;
            _compiler = compiler;
        }

        public void Initialize() {
            _registry.RegisterCommand(
                "cancelAll",
                new CommandSchema()
                    .WithDescription("Clears the current execution queue of any pending or executing tasks")
                    .ExecutesImmediately(true),
                CancelAll);
            _registry.RegisterCommand(
                "help",
                new CommandSchema()
                    .WithDescription("Outputs a list of functions and how to use them")
                    .Optional("functionName", 0, "", "A specific function you want to know the use of")
                    .ExecutesImmediately(true),
                ShowHelpText
                );
            ProcessCommands(_cts.Token);
        }

        public void Dispose() {
            _cts.Cancel();
        }

        async void ProcessCommands(CancellationToken token) {
            LogDispatch.Log("CommandManager", $"Command Processing Started: {_commandQueue.Count} unhandled commands pushed", LogLevel.Success);
            while(true) {
                if(_commandQueue.Count > 0) {
                    try {
                        await RunCommand(_commandQueue.Dequeue(), token);
                    } catch(Exception e) {
                        LogDispatch.Log("CommandManager", e.ToString(), LogLevel.Error);
                    }
                } else {
                    await UniTask.Yield();
                }

                if(token.IsCancellationRequested) return;
            }
        }

        async UniTask RunCommand(Command command, CancellationToken token) {
            if(!_registry.Schemas.ContainsKey(command.CommandName)) throw new CommandException($"Internal Error, not function bound for command {command.CommandName}");
            if(command.IsRemote && _registry.Schemas[command.CommandName].LocalOnly) {
                LogDispatch.Log("CommandManager", "Remote command rejected: local-only command.", LogLevel.Warning);
                return;
            }
            command.BoundArgs.IsRemote = command.IsRemote;
            var callback = _registry.Callbacks[command.CommandName];
            try {
                await callback.Invoke(command.BoundArgs, token);
            } catch(Exception e) {
                LogDispatch.Log("CommandManager",
                    CommandPrivacy.Error(command.CommandName + " " +
                        string.Join(" ", command.RawTokens ?? Array.Empty<string>()), _registry, e),
                    LogLevel.Error);
            }
        }

        public void PushCommand(string keyword, params string[] args) {
            try {
                // Get our command for this keyword and try to compile it (compilation may fail if it relies on a command that hasn't been registered yet, e.g. in a scene about to be loaded
                Command command = _compiler.CreateCommand(keyword, args);
                var result = _compiler.TryCompile(command);
                // Some commands are meant to skip the queue
                if(result.succesful && command.ExecuteImmediately) {
                    RunCommand(command, _cts.Token).Forget();
                } else {
                    _commandQueue.Enqueue(command);
                }
            } catch(Exception e) {
                LogDispatch.Log("CommandManager",
                    CommandPrivacy.Error(keyword + " " + string.Join(" ", args ?? Array.Empty<string>()), _registry, e),
                    LogLevel.Error);
            }
        }

        public void PushCommand(string raw) {
            try {
                Command command = _compiler.CreateCommand(raw);

                if(!command.IsCompiled) {
                    throw new CommandException(
                        $"Could not compile command '{command.CommandName}'.");
                }

                // Reuse the existing overload that respects ExecuteImmediately.
                PushCommand(command);
            } catch(Exception e) {
                LogDispatch.Log("CommandManager",
                    CommandPrivacy.Error(raw, _registry, e),
                    LogLevel.Error);
            }
        }

        public void PushCommand(Command command) {
            if(command.ExecuteImmediately) {
                RunCommand(command, _cts.Token).Forget();
            } else {
                _commandQueue.Enqueue(command);
            }
        }

        // Receiver boundary: check before binding so rejected provisioning tokens cannot
        // appear in argument errors. Recheck at execution in case registrations change.
        public bool TryPushRemoteCommand(string raw) {
            try {
                if(string.IsNullOrWhiteSpace(raw) || raw.Length > 2048 || raw.IndexOfAny(new[] { '\r', '\n', '\0' }) >= 0)
                    return RejectRemote();
                var tokens = CommandTokenizer.Tokenize(raw);
                if(tokens.Length == 0) return RejectRemote();
                return TryPushRemoteCommand(tokens[0], tokens[1..]);
            } catch { return RejectRemote(); }
        }

        public bool TryPushRemoteCommand(string keyword, string[] args) {
            try {
                if(string.IsNullOrWhiteSpace(keyword) || keyword.Length + string.Join(" ", args ?? Array.Empty<string>()).Length > 2048)
                    return RejectRemote();
                if(!_registry.Schemas.TryGetValue(keyword, out var schema) || schema.LocalOnly)
                    return RejectRemote();
                var command = _compiler.CreateCommand(keyword, args);
                if(!command.IsCompiled) return RejectRemote();
                command.MarkRemote();
                LogDispatch.Log("CommandManager", "Remote command accepted: " + command.CommandName, LogLevel.Info);
                PushCommand(command);
                return true;
            } catch { return RejectRemote(); }
        }

        static bool RejectRemote() {
            LogDispatch.Log("CommandManager", "Remote command rejected: invalid, unknown or local-only command.", LogLevel.Warning);
            return false;
        }

        async UniTask CancelAll(BoundArgs args, CancellationToken cancellationToken) {
            LogDispatch.Log("CommandManager", "Cancelling all current actions and clearing command buffer", LogLevel.Info);
            _cts.Cancel();
            _cts = new();
            _commandQueue.Clear();
            await UniTask.Yield();
            await UniTask.Delay(250);
            ProcessCommands(_cts.Token);
        }

        UniTask ShowHelpText(BoundArgs args, CancellationToken cancellationToken) {
            string functionName = args.Get<string>("functionName");
            string helpText;
            if(string.IsNullOrWhiteSpace(functionName)) {
                helpText = HelpGenerator.GenerateHelpString(_registry.Schemas);
            } else {
                if(!_registry.Schemas.TryGetValue(functionName, out var schema)) throw new CommandArgumentException($"Function {functionName} is not a registered function");
                helpText = HelpGenerator.GenerateUsage(functionName, schema);
            }
            LogDispatch.Log($"CommandManager", helpText);
            return UniTask.CompletedTask;
        }
    }
}
