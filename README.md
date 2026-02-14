Generates a Visual Studio Solution (.sln) file in the folder the exe is run from.

Adds all directories and any .csproj or .sqlproj files included in them.

Ensure your .csproj or .sqlproj files are declared in your sub folders, and ensure your directory tree is as you want it to show in the solution.

Then, just copy SolutionGenerator.exe into the root folder and run.

A .sln with the same name as the root folder will be generated within the same folder the .exe is run from, you can then load the .sln in Visual Studio.
