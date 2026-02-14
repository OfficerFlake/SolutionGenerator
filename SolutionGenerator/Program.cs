using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Linq;

class Program
{
    static void Main()
    {
        // Use current directory where the EXE is run
        string rootPath = Directory.GetCurrentDirectory();
        Console.WriteLine($"Scanning directory: {rootPath}");

        var generator = new SolutionGenerator(rootPath);
        generator.GenerateSolutionFile();
    }
}

class SolutionGenerator
{
    private readonly string rootPath;
    private readonly List<Project> projects = new();
    private readonly List<FolderNode> allFolders = new();

    // Standard VS Project Type GUIDs
    private const string CsprojTypeGuid = "{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}";
    private const string SqlprojTypeGuid = "{C1CDDADD-3331-4169-B71E-D4D1E13132D7}";
    private const string SolutionFolderGuid = "{2150E333-8FDC-42A3-9474-1A3956D46DE8}";

    private static readonly string[] ExcludedFolderNames = { "bin", "obj", ".vs", ".git", "TestResults" };

    public SolutionGenerator(string rootPath)
    {
        this.rootPath = Path.GetFullPath(rootPath);
    }

    public void GenerateSolutionFile()
    {
        var rootNode = new FolderNode(rootPath);
        BuildFolderTree(rootNode);

        string slnContent = BuildSolutionContent(rootNode);
        string slnPath = Path.Combine(rootPath, $"{Path.GetFileName(rootPath)}.sln");

        File.WriteAllText(slnPath, slnContent, Encoding.UTF8);
        Console.WriteLine($"Success! Solution created: {slnPath}");
    }

    private void BuildFolderTree(FolderNode current)
    {
        foreach (var dir in Directory.GetDirectories(current.FullPath))
        {
            var folderName = Path.GetFileName(dir);
            if (ExcludedFolderNames.Contains(folderName, StringComparer.OrdinalIgnoreCase)) continue;

            var projFiles = Directory.GetFiles(dir, "*.*proj", SearchOption.TopDirectoryOnly);
            if (projFiles.Length > 0)
            {
                foreach (var path in projFiles)
                {
                    var proj = new Project
                    {
                        Name = Path.GetFileNameWithoutExtension(path),
                        RelativePath = GetRelativePath(rootPath, path),
                        Guid = Guid.NewGuid(),
                        ParentFolder = current,
                        IsSqlProj = path.EndsWith(".sqlproj", StringComparison.OrdinalIgnoreCase)
                    };
                    projects.Add(proj);
                }
                continue; 
            }

            var child = new FolderNode(dir) { Parent = current };
            allFolders.Add(child);
            BuildFolderTree(child);
        }
    }

    private string BuildSolutionContent(FolderNode rootNode)
    {
        var sb = new StringBuilder();

        // 1. Header
        sb.AppendLine("\uFEFF"); // UTF-8 BOM
        sb.AppendLine("Microsoft Visual Studio Solution File, Format Version 12.00");
        sb.AppendLine("# Visual Studio Version 17");
        sb.AppendLine("VisualStudioVersion = 17.0.31903.59");
        sb.AppendLine("MinimumVisualStudioVersion = 10.0.40219.1");

        // 2. Project Definitions
        foreach (var proj in projects)
        {
            string typeGuid = proj.IsSqlProj ? SqlprojTypeGuid : CsprojTypeGuid;
            sb.AppendLine($"Project(\"{typeGuid}\") = \"{proj.Name}\", \"{proj.RelativePath}\", \"{{{proj.Guid.ToString().ToUpper()}}}\"");
            sb.AppendLine("EndProject");
        }

        foreach (var folder in allFolders)
        {
            sb.AppendLine($"Project(\"{SolutionFolderGuid}\") = \"{folder.Name}\", \"{folder.Name}\", \"{{{folder.Guid.ToString().ToUpper()}}}\"");
            sb.AppendLine("EndProject");
        }

        // 3. Global Section
        sb.AppendLine("Global");

        // Configuration Platforms (Mandatory for VS to not 'bitch')
        sb.AppendLine("\tGlobalSection(SolutionConfigurationPlatforms) = preSolution");
        sb.AppendLine("\t\tDebug|Any CPU = Debug|Any CPU");
        sb.AppendLine("\t\tRelease|Any CPU = Release|Any CPU");
        sb.AppendLine("\tEndGlobalSection");

        // Map Project Configs to Solution Configs
        sb.AppendLine("\tGlobalSection(ProjectConfigurationPlatforms) = postSolution");
        foreach (var proj in projects)
        {
            string guid = proj.Guid.ToString().ToUpper();
            string cpuConfig = proj.IsSqlProj ? "Any CPU" : "Any CPU"; //Why the hell did they write the SDK-Style (Preview) for .sqlproj to use NO space? derp!?
            sb.AppendLine($"\t\t{{{guid}}}.Debug|Any CPU.ActiveCfg = Debug|{cpuConfig}");
            sb.AppendLine($"\t\t{{{guid}}}.Debug|Any CPU.Build.0 = Debug|{cpuConfig}");
            sb.AppendLine($"\t\t{{{guid}}}.Release|Any CPU.ActiveCfg = Release|{cpuConfig}");
            sb.AppendLine($"\t\t{{{guid}}}.Release|Any CPU.Build.0 = Release|{cpuConfig}");
        }
        sb.AppendLine("\tEndGlobalSection");

        sb.AppendLine("\tGlobalSection(SolutionProperties) = preSolution");
        sb.AppendLine("\t\tHideSolutionNode = FALSE");
        sb.AppendLine("\tEndGlobalSection");

        // 4. Nesting Logic
        sb.AppendLine("\tGlobalSection(NestedProjects) = preSolution");
        foreach (var proj in projects)
        {
            if (proj.ParentFolder != null && proj.ParentFolder != rootNode)
                sb.AppendLine($"\t\t{{{proj.Guid.ToString().ToUpper()}}} = {{{proj.ParentFolder.Guid.ToString().ToUpper()}}}");
        }
        foreach (var folder in allFolders)
        {
            if (folder.Parent != null && folder.Parent != rootNode)
                sb.AppendLine($"\t\t{{{folder.Guid.ToString().ToUpper()}}} = {{{folder.Parent.Guid.ToString().ToUpper()}}}");
        }
        sb.AppendLine("\tEndGlobalSection");

        sb.AppendLine("EndGlobal");
        return sb.ToString();
    }

    private string GetRelativePath(string basePath, string fullPath)
    {
        return Path.GetRelativePath(basePath, fullPath);
    }
}

class FolderNode
{
    public string FullPath { get; }
    public string Name { get; }
    public Guid Guid { get; } = Guid.NewGuid();
    public FolderNode Parent { get; set; }

    public FolderNode(string fullPath)
    {
        FullPath = fullPath;
        Name = Path.GetFileName(fullPath);
    }
}

class Project
{
    public string Name { get; set; }
    public string RelativePath { get; set; }
    public Guid Guid { get; set; }
    public FolderNode ParentFolder { get; set; }
    public bool IsSqlProj { get; set; }
}