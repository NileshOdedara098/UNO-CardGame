using System.Linq;
using System.Text.RegularExpressions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UNOCardGame.Tests.EditMode
{
    public class ArchitectureTests
    {
        private static readonly Type[] SingletonTypes =
        {
            typeof(GameManager),
            typeof(AudioManager),
            typeof(VfxManager),
        };

        private readonly List<Object> createdObjects = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            ClearSingletonInstances();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            ClearSingletonInstances();
        }

        private static void ClearSingletonInstances()
        {
            foreach (Type singletonType in SingletonTypes)
            {
                singletonType.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, null);
            }
        }

        [Test]
        public void PureDomainTypes_DoNotDependOn_UnityUI_TMPro_Or_MonoBehaviour()
        {
            Type[] pureDomainTypes =
            {
                typeof(RuleEngine),
                typeof(Card),
                typeof(CardType_UNO),
                typeof(PenaltyStackingRule),
                typeof(MatchMode),
                typeof(AiDifficulty),
                typeof(IPlayer),
                typeof(PlayerBase),
                typeof(HumanPlayer),
                typeof(AiPlayer),
                typeof(IAiStrategy),
                typeof(ColorMatchStrategy),
                typeof(WildCardStrategy),
                typeof(CasualPlayStrategy),
                typeof(TacticalPlayStrategy),
                typeof(StackPenaltyStrategy),
                typeof(DrawCardStrategy),
                typeof(Colors),
            };

            foreach (Type domainType in pureDomainTypes)
            {
                Assert.IsFalse(
                    typeof(MonoBehaviour).IsAssignableFrom(domainType),
                    $"{domainType.Name} must remain a pure non-MonoBehaviour type.");

                const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

                foreach (FieldInfo field in domainType.GetFields(flags))
                {
                    AssertNotUiType(domainType, $"field '{field.Name}'", field.FieldType, new HashSet<Type>());
                }

                foreach (PropertyInfo prop in domainType.GetProperties(flags))
                {
                    AssertNotUiType(domainType, $"property '{prop.Name}'", prop.PropertyType, new HashSet<Type>());
                }

                foreach (MethodInfo method in domainType.GetMethods(flags))
                {
                    AssertNotUiType(domainType, $"return type of '{method.Name}'", method.ReturnType, new HashSet<Type>());
                    foreach (ParameterInfo param in method.GetParameters())
                    {
                        AssertNotUiType(domainType, $"parameter '{param.Name}' of '{method.Name}'", param.ParameterType, new HashSet<Type>());
                    }
                }
            }
        }

        [Test]
        public void RuntimeMonoBehaviours_LiveInAssemblyCSharp_AndMatchFileNames()
        {
            Type[] expectedMonoBehaviours =
            {
                typeof(GameManager),
                typeof(UIManager),
                typeof(TurnManager),
                typeof(DeckManager),
                typeof(PlayerManager),
                typeof(Card_UI),
                typeof(AudioManager),
                typeof(VfxManager),
            };

            string scriptsDir = Path.Combine(Application.dataPath, "Scripts", "UNO-Game");
            Assert.IsTrue(Directory.Exists(scriptsDir), $"Expected directory at {scriptsDir}");

            foreach (Type mbType in expectedMonoBehaviours)
            {
                Assert.IsTrue(typeof(MonoBehaviour).IsAssignableFrom(mbType), $"{mbType.Name} must inherit MonoBehaviour.");
                Assert.AreEqual(
                    "Assembly-CSharp",
                    mbType.Assembly.GetName().Name,
                    $"{mbType.Name} must stay in Assembly-CSharp to preserve Start.unity UnityEvent bindings.");

                string expectedPath = Path.Combine(scriptsDir, $"{mbType.Name}.cs");
                Assert.IsTrue(
                    File.Exists(expectedPath),
                    $"Expected matching script file for {mbType.Name} at {expectedPath}.");
            }
        }

        [Test]
        public void RuntimeScripts_MonoBehavioursMatchFileName_AndLiveInAssemblyCSharp()
        {
            string[] scriptGuids = AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets/Scripts" });
            Assert.IsNotEmpty(scriptGuids, "Expected MonoScripts under Assets/Scripts.");

            foreach (string guid in scriptGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith("Assets/Scripts/Editor/", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var monoScript = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                Assert.IsNotNull(monoScript, $"Failed to load MonoScript at {path}");

                Type scriptClass = monoScript.GetClass();
                if (scriptClass == null || !typeof(MonoBehaviour).IsAssignableFrom(scriptClass))
                {
                    continue;
                }

                string fileName = Path.GetFileNameWithoutExtension(path);
                Assert.AreEqual(
                    fileName,
                    scriptClass.Name,
                    $"MonoBehaviour '{scriptClass.Name}' at '{path}' must match its filename '{fileName}.cs'.");
                Assert.AreEqual(
                    "Assembly-CSharp",
                    scriptClass.Assembly.GetName().Name,
                    $"Runtime MonoBehaviour '{scriptClass.Name}' must stay in Assembly-CSharp.");
            }
        }

        [TestCase(typeof(GameManager))]
        [TestCase(typeof(AudioManager))]
        [TestCase(typeof(VfxManager))]
        public void Singletons_SetInstanceInAwake_AndClearInOnDestroy(Type singletonType)
        {
            var go = new GameObject($"Test_{singletonType.Name}");
            createdObjects.Add(go);

            Component instance = go.AddComponent(singletonType);
            PropertyInfo instanceProp = singletonType.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
            Assert.IsNotNull(instanceProp, $"{singletonType.Name} must expose public static Instance property.");

            MethodInfo awake = singletonType.GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            MethodInfo onDestroy = singletonType.GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(awake, $"{singletonType.Name} must define Awake().");
            Assert.IsNotNull(onDestroy, $"{singletonType.Name} must define OnDestroy().");

            awake.Invoke(instance, null);
            Assert.AreSame(instance, instanceProp.GetValue(null), $"{singletonType.Name}.Awake() must assign Instance.");

            onDestroy.Invoke(instance, null);
            Assert.IsNull(instanceProp.GetValue(null), $"{singletonType.Name}.OnDestroy() must clear Instance to null.");
        }

        [Test]
        public void Managers_ExposeReadOnlyPlayerAndScoreCollections()
        {
            PropertyInfo playersProp = typeof(PlayerManager).GetProperty("Players", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(playersProp);
            Assert.AreEqual(typeof(IReadOnlyList<IPlayer>), playersProp.PropertyType);

            PropertyInfo scoresProp = typeof(GameManager).GetProperty("PlayerScores", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(scoresProp);
            Assert.AreEqual(typeof(IReadOnlyDictionary<string, int>), scoresProp.PropertyType);
        }

        [Test]
        public void Prefabs_HaveZeroMissingScripts()
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" });
            Assert.IsNotEmpty(prefabGuids, "Expected at least one prefab under Assets/Prefabs.");

            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Failed to load prefab at {path}");

                foreach (Transform node in prefab.GetComponentsInChildren<Transform>(true))
                {
                    int missingCount = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject);
                    Assert.AreEqual(0, missingCount, $"Prefab '{path}' object '{node.name}' has {missingCount} missing script(s).");
                }
            }
        }

        private static void AssertNotUiType(Type owner, string memberDesc, Type targetType, HashSet<Type> visited)
        {
            if (targetType == null || !visited.Add(targetType)) return;

            if (targetType.HasElementType)
            {
                AssertNotUiType(owner, memberDesc, targetType.GetElementType(), visited);
            }

            if (targetType.IsGenericType)
            {
                foreach (Type genericArg in targetType.GetGenericArguments())
                {
                    AssertNotUiType(owner, memberDesc, genericArg, visited);
                }
            }

            string ns = targetType.Namespace ?? string.Empty;
            bool forbidden =
                ns.StartsWith("UnityEngine.UI", StringComparison.Ordinal) ||
                ns.StartsWith("TMPro", StringComparison.Ordinal) ||
                typeof(MonoBehaviour).IsAssignableFrom(targetType);

            Assert.IsFalse(
                forbidden,
                $"{owner.Name} {memberDesc} must not reference UI/TMPro/MonoBehaviour type '{targetType.FullName}'.");
        }

        [Test]
        public void Scenes_HaveZeroMissingScripts()
        {
            var scenePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (!string.IsNullOrEmpty(s.path) && File.Exists(s.path)) scenePaths.Add(s.path);
            }

            string[] sceneFolders = { "Assets/Scenes" };
            foreach (string folder in sceneFolders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!string.IsNullOrEmpty(path) && File.Exists(path)) scenePaths.Add(path);
                }
            }

            if (scenePaths.Count == 0) Assert.Inconclusive("No scene files found in EditorBuildSettings or configured scene folders.");

            // Inspect YAML m_Script references directly so open/dirty Editor scenes are never disturbed.
            var nullScriptRegex = new Regex(@"^\s*m_Script:\s*\{fileID:\s*0\s*\}", RegexOptions.Compiled);
            var guidScriptRegex = new Regex(@"^\s*m_Script:\s*\{[^}]*\bguid:\s*([0-9a-fA-F]{32})", RegexOptions.Compiled);
            var violations = new List<string>();

            foreach (string scenePath in scenePaths.OrderBy(p => p))
            {
                string[] lines = File.ReadAllLines(scenePath);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (nullScriptRegex.IsMatch(lines[i]))
                    {
                        violations.Add($"{scenePath}:{i + 1}: null m_Script reference ({{fileID: 0}})");
                        continue;
                    }

                    Match m = guidScriptRegex.Match(lines[i]);
                    if (m.Success)
                    {
                        string scriptGuid = m.Groups[1].Value;
                        if (string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(scriptGuid)))
                        {
                            violations.Add($"{scenePath}:{i + 1}: missing script asset for GUID {scriptGuid}");
                        }
                    }
                }
            }

            Assert.IsEmpty(violations, "Scene missing-script violations:\n" + string.Join("\n", violations));
        }

        [Test]
        public void SpecTestRefs_ResolveToExistingNUnitTests()
        {
            string packDir = ResolveExternalProjectPackDir();
            if (string.IsNullOrEmpty(packDir))
            {
                Assert.Inconclusive("No external unity-project-* pack matched (set UNITY_PROJECT_PACK_DIR to enforce).");
            }

            string specsDir = Path.Combine(packDir, "designs", "specs");
            if (!Directory.Exists(specsDir))
            {
                Assert.Inconclusive($"No designs/specs directory found in pack '{packDir}'.");
            }

            var referencedTests = new List<(string specName, string testRef)>();
            foreach (string specFile in Directory.GetFiles(specsDir, "*.md"))
            {
                if (Path.GetFileName(specFile).StartsWith("_TEMPLATE", StringComparison.OrdinalIgnoreCase)) continue;
                foreach (string testRef in ParseSpecTestRefs(File.ReadAllText(specFile)))
                {
                    referencedTests.Add((Path.GetFileName(specFile), testRef));
                }
            }

            if (referencedTests.Count == 0)
            {
                Assert.Inconclusive("No editmode_tests/playmode_tests entries declared in specs.");
            }

            var discoveredTests = CollectLoadedNUnitTestNames();
            var missing = new List<string>();
            foreach (var item in referencedTests)
            {
                if (!discoveredTests.Contains(item.testRef))
                {
                    missing.Add($"{item.specName}: referenced test '{item.testRef}' not found in loaded NUnit assemblies.");
                }
            }

            Assert.IsEmpty(missing, "Unresolved spec test_ref entries:\n" + string.Join("\n", missing));
        }

        private static string ResolveExternalProjectPackDir()
        {
            string envDir = Environment.GetEnvironmentVariable("UNITY_PROJECT_PACK_DIR");
            if (!string.IsNullOrEmpty(envDir) && Directory.Exists(envDir)) return envDir;

            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string pluginsRoot = Path.Combine(home, ".gemini", "config", "plugins");
            if (!Directory.Exists(pluginsRoot)) return null;

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."))
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var wsRegex = new Regex(@"""workspacePath""\s*:\s*""([^""]+)""", RegexOptions.Compiled);

            foreach (string pack in Directory.GetDirectories(pluginsRoot, "unity-project-*"))
            {
                string metaPath = Path.Combine(pack, "project.json");
                if (!File.Exists(metaPath)) continue;
                Match m = wsRegex.Match(File.ReadAllText(metaPath));
                if (!m.Success) continue;
                string ws = m.Groups[1].Value.Replace(@"\\", @"\");
                try
                {
                    string normalized = Path.GetFullPath(ws)
                        .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    if (string.Equals(normalized, projectRoot, StringComparison.OrdinalIgnoreCase))
                    {
                        return pack;
                    }
                }
                catch (Exception)
                {
                    // Ignore malformed workspace paths in unrelated packs.
                }
            }

            return null;
        }

        private static IEnumerable<string> ParseSpecTestRefs(string mdText)
        {
            if (!mdText.StartsWith("---")) yield break;
            string[] parts = mdText.Split(new[] { "---" }, 3, StringSplitOptions.None);
            if (parts.Length < 3) yield break;

            string activeKey = null;
            foreach (string rawLine in parts[1].Split('\n'))
            {
                string line = rawLine.TrimEnd('\r');
                string trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#")) continue;

                if (trimmed.StartsWith("- ") && (activeKey == "editmode_tests" || activeKey == "playmode_tests"))
                {
                    string item = trimmed.Substring(2).Trim().Trim('"', '\'');
                    if (!string.IsNullOrEmpty(item)) yield return item;
                    continue;
                }

                if (line.StartsWith(" ") || line.StartsWith("\t") || !line.Contains(":")) continue;

                int idx = line.IndexOf(':');
                string key = line.Substring(0, idx).Trim();
                string val = line.Substring(idx + 1).Split(new[] { " #" }, StringSplitOptions.None)[0].Trim();
                activeKey = key;

                if ((key == "editmode_tests" || key == "playmode_tests") && val.StartsWith("[") && val.EndsWith("]"))
                {
                    string inner = val.Substring(1, val.Length - 2).Trim();
                    if (!string.IsNullOrEmpty(inner))
                    {
                        foreach (string entry in inner.Split(','))
                        {
                            string clean = entry.Trim().Trim('"', '\'');
                            if (!string.IsNullOrEmpty(clean)) yield return clean;
                        }
                    }
                }
            }
        }

        private static HashSet<string> CollectLoadedNUnitTestNames()
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try
                {
                    types = asm.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types.Where(t => t != null).ToArray();
                }

                foreach (Type t in types)
                {
                    foreach (MethodInfo method in t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
                    {
                        bool isTest = method.GetCustomAttributes(true).Any(a =>
                        {
                            string attrName = a.GetType().Name;
                            return attrName == "TestAttribute" || attrName == "UnityTestAttribute" || attrName == "TestCaseAttribute";
                        });
                        if (!isTest) continue;

                        names.Add(method.Name);
                        names.Add($"{t.Name}.{method.Name}");
                        if (!string.IsNullOrEmpty(t.FullName)) names.Add($"{t.FullName}.{method.Name}");
                    }
                }
            }
            return names;
        }

    }
}
