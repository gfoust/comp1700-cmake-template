using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Windows.Threading;
using System.Xml.Linq;
using EnvDTE;
using Microsoft.VisualStudio.TemplateWizard;

[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

namespace Comp1700
{
    // Creates a CMake project folder from the files listed in the template's <WizardData>,
    // then opens it with File > Open > Folder. VS creates no project itself (see the
    // VCWizard parameter below), which is how VS's built-in CMake template works too.
    public class CMakeProjectWizard : IWizard
    {
        private class TemplateFile
        {
            public string Source;
            public string Target;
            public bool Replace;
            public bool OpenInEditor;
        }

        private DTE dte;
        private string templateDir;
        private string destDir;
        private List<KeyValuePair<string, string>> tokens;
        private List<TemplateFile> files;

        public void RunStarted(object automationObject, Dictionary<string, string> replacements,
                               WizardRunKind runKind, object[] customParams)
        {
            dte = (DTE)automationObject;
            templateDir = Path.GetDirectoryName((string)customParams[0]);
            // Same logic as VS's built-in CMake wizard. VS asks for a solution name only when
            // "Place solution and project in the same directory" is unchecked. If it's checked,
            // $solutiondirectory$ isn't the chosen folder, so we use the project directory and
            // the flat layout. If it's unchecked, the project goes in a subfolder of the
            // solution directory: the nested layout.
            string layout;
            replacements.TryGetValue("$specifiedsolutionname$", out string solutionName);
            if (string.IsNullOrEmpty(solutionName))
            {
                layout = "flat";
                destDir = replacements["$destinationdirectory$"];
                replacements["$createsolutiondirectory"] = bool.FalseString;
                replacements["$specifiedsolutionname$"] = replacements["$projectname$"];
                replacements["$solutiondirectory$"] = destDir;
            }
            else
            {
                layout = "nested";
                destDir = replacements["$solutiondirectory$"];
                replacements["$createsolutiondirectory"] = bool.TrueString;
            }
            tokens = replacements.Where(kv => kv.Key != "$wizarddata$").ToList();

            // Matches IgnoreProjectParameter="VCWizard" in the template: tells VS not to create
            // the <Project File="CustomWizard"> itself.
            replacements["VCWizard"] = "True";

            files = XElement.Parse("<root>" + replacements["$wizarddata$"] + "</root>")
                .Descendants()
                .Where(e => e.Name.LocalName == "File")
                .Where(e => ((string)e.Attribute("Layout") ?? layout) == layout)
                .Select(e => new TemplateFile
                {
                    Source = (string)e.Attribute("Source"),
                    Target = Replace((string)e.Attribute("Target") ?? (string)e.Attribute("Source"), tokens),
                    Replace = (bool?)e.Attribute("Replace") ?? false,
                    OpenInEditor = (bool?)e.Attribute("OpenInEditor") ?? false,
                })
                .ToList();
        }

        public void RunFinished()
        {
            try
            {
                var utf8 = new UTF8Encoding(false);
                foreach (var file in files)
                {
                    string text = File.ReadAllText(Path.Combine(templateDir, file.Source));
                    if (file.Replace)
                        text = Replace(text, tokens);
                    string target = Path.Combine(destDir, file.Target);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.WriteAllText(target, text, utf8);
                }
                dte.ExecuteCommand("File.OpenFolder", "\"" + destDir + "\"");

                // Open files once the folder has loaded, so loading it doesn't close them.
                Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
                {
                    foreach (var file in files.Where(f => f.OpenInEditor))
                        dte.ItemOperations.OpenFile(Path.Combine(destDir, file.Target));
                }));
            }
            catch (Exception e)
            {
                MessageBox.Show("Could not create the project:\n\n" + e, "Comp 1700 CMake Project",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string Replace(string text, List<KeyValuePair<string, string>> tokens)
        {
            foreach (var kv in tokens)
                text = text.Replace(kv.Key, kv.Value);
            return text;
        }

        public void ProjectFinishedGenerating(Project project) { }
        public void ProjectItemFinishedGenerating(ProjectItem projectItem) { }
        public bool ShouldAddProjectItem(string filePath) { return true; }
        public void BeforeOpeningFile(ProjectItem projectItem) { }
    }
}
