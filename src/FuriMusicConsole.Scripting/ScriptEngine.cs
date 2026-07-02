using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using System.Threading.Tasks;
using FuriMusicConsole.Core.DSP;

namespace FuriMusicConsole.Scripting;

public class ScriptResult
{
    public bool Success { get; }
    public Exception? Exception { get; }
    public List<string> Errors { get; } = new();

    public ScriptResult(bool success, Exception? exception = null, List<string>? errors = null)
    {
        Success = success;
        Exception = exception;
        if (errors != null)
        {
            Errors = errors;
        }
    }
}

public class ScriptEngine
{
    private readonly SynthScriptContext _context;
    private readonly ScriptOptions _options;
    private CollectibleAssemblyLoadContext? _currentAlc;

    public ScriptEngine(SynthScriptContext context)
    {
        _context = context;
        _options = ScriptOptions.Default
            .WithReferences(
                typeof(SynthScriptContext).Assembly,
                typeof(IOscillator).Assembly
            )
            .WithImports(
                "System",
                "System.Collections.Generic",
                "FuriMusicConsole.Core.DSP",
                "FuriMusicConsole.Scripting"
            );
    }

    public void Warmup()
    {
        Task.Run(async () =>
        {
            try
            {
                await CSharpScript.RunAsync("int x = 1;", _options, globals: _context);
            }
            catch
            {
                // Ignore warmup failures
            }
        });
    }

    public async Task<ScriptResult> ExecuteAsync(string code)
    {
        try
        {
            await CSharpScript.RunAsync(code, _options, globals: _context);
            return new ScriptResult(true);
        }
        catch (CompilationErrorException ex)
        {
            var errors = new List<string>();
            foreach (var diag in ex.Diagnostics)
            {
                errors.Add(diag.ToString());
            }
            return new ScriptResult(false, ex, errors);
        }
        catch (Exception ex)
        {
            return new ScriptResult(false, ex, new List<string> { ex.Message });
        }
    }

    public ScriptResult LoadAndRunTrack(string code, out WeakReference? alcWeakRef)
    {
        alcWeakRef = null;
        try
        {
            // REQ-REP-MOD-01: Parse the C# code using Roslyn
            var syntaxTree = CSharpSyntaxTree.ParseText(code);

            // REQ-REP-MOD-03: Gather metadata references from current AppDomain
            var references = new List<MetadataReference>();
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                {
                    references.Add(MetadataReference.CreateFromFile(assembly.Location));
                }
            }

            var assemblyName = "LiveTrack_" + Guid.NewGuid().ToString("N");
            var compilation = CSharpCompilation.Create(
                assemblyName,
                new[] { syntaxTree },
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

            using var peStream = new MemoryStream();
            var emitResult = compilation.Emit(peStream);

            if (!emitResult.Success)
            {
                var errors = new List<string>();
                foreach (var diag in emitResult.Diagnostics)
                {
                    if (diag.Severity == DiagnosticSeverity.Error)
                    {
                        errors.Add(diag.ToString());
                    }
                }
                return new ScriptResult(false, new Exception("Compilation failed"), errors);
            }

            peStream.Position = 0;

            // REQ-REP-MOD-07: Unload the previous ALC
            UnloadCurrentAlc();

            // REQ-REP-MOD-02: Create new collectible ALC
            _currentAlc = new CollectibleAssemblyLoadContext();
            alcWeakRef = new WeakReference(_currentAlc, trackResurrection: true);

            var assemblyLoaded = _currentAlc.LoadFromStream(peStream);

            // REQ-REP-MOD-04: Search for LiveTrack class
            var type = assemblyLoaded.GetType("LiveTrack");
            if (type == null)
            {
                return new ScriptResult(false, new Exception("Class 'LiveTrack' not found in compiled assembly."));
            }

            // REQ-REP-MOD-05: Expose void Run(SynthScriptContext)
            var method = type.GetMethod("Run", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(SynthScriptContext) }, null);
            if (method == null)
            {
                return new ScriptResult(false, new Exception("Method 'public void Run(SynthScriptContext)' not found in 'LiveTrack' class."));
            }

            // Instantiate and run
            var instance = Activator.CreateInstance(type);
            method.Invoke(instance, new object[] { _context });

            return new ScriptResult(true);
        }
        catch (Exception ex)
        {
            var innerEx = ex.InnerException ?? ex;
            return new ScriptResult(false, innerEx, new List<string> { innerEx.Message });
        }
    }

    public void UnloadCurrentAlc()
    {
        if (_currentAlc != null)
        {
            _currentAlc.Unload();
            _currentAlc = null;

            // Trigger garbage collection to clean up the assembly load context
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }
}
