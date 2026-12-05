//  Distant Lands 2026
//  COZY: Stylized Weather 4
//  All code included in this file is protected under the Unity Asset Store Eula

using System.Linq;
using System.Text;

namespace DistantLands.Cozy.EditorScripts.Generation
{
    public class GenerateFeatures : IGeneration
    {
        private const string TEMPLATE_PATH = "Packages/space.distantlands.cozyweather.core/Editor/Utility/Code Generation/Templates/StyleTemplate.txt";
        private const string OUTPUT_PATH = "Packages/space.distantlands.cozyweather.core/Runtime/Utility/Preferences";

        public void Generate(LayerData[] data)
        {
            if (!GenerateVariableStack.ReadFile(out string fileContent, TEMPLATE_PATH))
                return;

            StringBuilder featuresBuilder = new();
            StringBuilder qualityBuilder = new();
            StringBuilder applyQualityBuilder = new();

            foreach (var layer in data)
            {
                if (!layer.features.Any(x => x.featureUsage.HasFlag(FeatureUsage.ToggleOnly))) continue;
                featuresBuilder.AppendLine();
                featuresBuilder.AppendLine($"        public bool Use{layer.name} => use{layer.name};");
                featuresBuilder.AppendLine($"        [SerializeField]");
                featuresBuilder.AppendLine($"        private bool use{layer.name};");
                featuresBuilder.AppendLine("");

                foreach (var feature in layer.features)
                {
                    if (feature != null && feature.featureUsage.HasFlag(FeatureUsage.ToggleOnly))
                    {
                        featuresBuilder.AppendLine($"        public bool Use{layer.name}{feature.name} => use{layer.name} && use{layer.name}{feature.name};");
                        featuresBuilder.AppendLine($"        [SerializeField]");
                        featuresBuilder.AppendLine($"        private bool use{layer.name}{feature.name};");
                        featuresBuilder.AppendLine($"        public void Toggle{layer.name}{feature.name}() " + "{");
                        featuresBuilder.AppendLine($"            use{layer.name}{feature.name} = !use{layer.name}{feature.name};");
                        featuresBuilder.AppendLine($"            if (CozyWeather.Instance) CozyWeather.Instance.ResetQuality();");
                        featuresBuilder.AppendLine("         }");

                        var qualityVariables = feature.variables.Where(v => v.VariableUsage.HasFlag(VariableUsage.Quality)).ToArray();
                        if (qualityVariables.Length == 0) continue;

                        string groupName = $"{layer.name}{feature.name}Quality";
                        string fieldName = $"quality{layer.name}{feature.name}";
                        qualityBuilder.AppendLine($"        [System.Serializable]");
                        qualityBuilder.AppendLine($"        public class {groupName}");
                        qualityBuilder.AppendLine("        {");
                        foreach (var variable in qualityVariables)
                        {
                            string variableName = GenerateVariableStack.VariableName(variable.Name);
                            if (variable.TypeValueString != "Float" || string.IsNullOrEmpty(variable.PresetValue) ||
                                !variable.PresetValue.StartsWith("Constant<FloatValue>(") || !variable.PresetValue.EndsWith(")"))
                                throw new System.InvalidOperationException($"Quality setting {layer.name}{feature.name}{variable.Name} requires a constant float preset.");
                            string defaultValue = variable.PresetValue.Replace("Constant<FloatValue>(", "").TrimEnd(')');
                            string minimum = variable.Name == "Resolution" ? "8" :
                                variable.Name == "StepSize" || variable.Name == "HighlightStepSize" ? "0.01f" : "1";
                            qualityBuilder.AppendLine($"            [Tooltip(\"{variable.Tooltip}\")]");
                            qualityBuilder.AppendLine($"            [Min({minimum})] public float {variableName} = {defaultValue};");
                            applyQualityBuilder.AppendLine($"            parameters.{GenerateVariableStack.VariableName($"{layer.name}{feature.name}{variable.Name}")}.value = Mathf.Max({minimum}, {fieldName}.{variableName});");
                        }
                        qualityBuilder.AppendLine("        }");
                        qualityBuilder.AppendLine($"        [SerializeField] private {groupName} {fieldName} = new {groupName}();");
                        qualityBuilder.AppendLine();
                    }
                }
            }

            GenerateVariableStack.Replace(ref fileContent, ("/*__FEATURES__*/", featuresBuilder.ToString()),
                ("/*__QUALITY__*/", qualityBuilder.ToString()),
                ("/*__APPLY_QUALITY__*/", applyQualityBuilder.ToString()));
            GenerateVariableStack.WriteFile(fileContent, OUTPUT_PATH, "CozyStyle", "cs");
        }
    }
}