using System;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;

// Runs EditMode test classes by reflection, for when `test run` would block on the "Scene(s) Have Been Modified" dialog
// (an open scene is dirty and only the user may save or discard it). Supports [OneTimeSetUp], [SetUp], [Test], [TestCase],
// [TearDown]; skips [UnityTest]. Run:
// unity command script run --file AgentScripts/Tests/RunTestsByReflection.cs --entry RunTestsByReflection.Run --args '["CreatureLabTests"]'
public static class RunTestsByReflection
{
    public static string Run(string classNames)
    {
        Assembly tests = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name.Contains("Tests.EditMode"))
            ?? throw new Exception("no EditMode test assembly loaded");
        var report = new StringBuilder();
        int passed = 0, failed = 0, skipped = 0;
        // "*" = every class with [Test] or [TestCase] methods.
        string[] names = classNames == "*"
            ? tests.GetTypes().Where(t => !t.IsAbstract && t.GetMethods().Any(m => m.GetCustomAttribute<TestAttribute>() != null
                || m.GetCustomAttributes<TestCaseAttribute>().Any())).Select(t => t.Name).ToArray()
            : classNames.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(n => n.Trim()).ToArray();
        foreach (string name in names)
        {
            Type type = tests.GetTypes().FirstOrDefault(t => t.Name == name) ?? throw new Exception("no test class " + name);
            MethodInfo[] methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
            object fixture = Activator.CreateInstance(type);
            try
            {
                Invoke(fixture, methods.Where(m => m.GetCustomAttribute<OneTimeSetUpAttribute>() != null));
            }
            catch (TargetInvocationException e)
            {
                failed++;
                report.AppendLine($"FAIL {type.Name} [OneTimeSetUp]: {e.InnerException?.Message.Trim()}");
                continue;
            }
            foreach (MethodInfo test in methods.Where(m => m.GetCustomAttribute<TestAttribute>() != null || m.GetCustomAttributes<TestCaseAttribute>().Any()))
            {
                object[][] cases = test.GetCustomAttributes<TestCaseAttribute>().Select(c => c.Arguments).ToArray();
                if (cases.Length == 0)
                {
                    // [TestCaseSource] / [Values] parameters: not supported here.
                    if (test.GetParameters().Length > 0)
                    {
                        skipped++;
                        report.AppendLine($"SKIP {type.Name}.{test.Name} (parameter source)");
                        continue;
                    }
                    cases = new[] { Array.Empty<object>() };
                }
                foreach (object[] args in cases)
                {
                    string label = $"{type.Name}.{test.Name}({string.Join(", ", args)})";
                    try
                    {
                        Invoke(fixture, methods.Where(m => m.GetCustomAttribute<SetUpAttribute>() != null));
                        test.Invoke(fixture, args);
                        passed++;
                    }
                    catch (TargetInvocationException e)
                    {
                        failed++;
                        report.AppendLine($"FAIL {label}: {e.InnerException?.Message.Trim()}");
                    }
                    finally
                    {
                        Invoke(fixture, methods.Where(m => m.GetCustomAttribute<TearDownAttribute>() != null));
                    }
                }
            }
        }
        report.Insert(0, $"passed {passed}, failed {failed}\n");
        return report.ToString();
    }

    static void Invoke(object fixture, System.Collections.Generic.IEnumerable<MethodInfo> methods)
    {
        foreach (MethodInfo method in methods)
            method.Invoke(method.IsStatic ? null : fixture, null);
    }
}
