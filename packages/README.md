# Local package folder

The samples restore `Facturely.XmlServer` from nuget.org. `nuget.config` in the parent folder looks for the `Facturely.*`
packages in this folder first: put a `Facturely.XmlServer.<version>.nupkg` you received as a file here to try it (the samples take
the highest version found, release candidates included). The `.nupkg` files are not tracked by git (`.gitignore`).
