# Local package folder

The samples restore `Facturely.XmlServer` from nuget.org. `nuget.config` in the parent folder looks for the `Facturely.*`
packages in this folder too: put a `Facturely.XmlServer.<version>.nupkg` you received as a file here and build with
`dotnet build -p:FacturelyXmlServerVersion=<version>` to try it (by default the samples take the newest released 1.x). The `.nupkg` files are not tracked by git (`.gitignore`).
