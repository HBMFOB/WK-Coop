using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Mono.Cecil;
using Newtonsoft.Json.Linq;

public sealed class Package
{
    public const string Id = "com.wkcoop.whiteknuckle";
    public Version Version;
    public string Name, Sha;
    public int Size;

    public static Package Latest(string json, Version installed)
    {
        Package best = null;
        foreach (var item in JArray.Parse(json))
        {
            string name = (string)item["name"];
            var match = Regex.Match(name ?? "", @"\AWKCoop-Setup-([0-9]+\.[0-9]+\.[0-9]+)\.exe\z");
            Version v;
            if (!match.Success || !Version.TryParse(match.Groups[1].Value, out v)
                || v <= installed || (best != null && v <= best.Version)) continue;
            best = new Package { Name = name, Version = v, Size = (int)item["size"], Sha = (string)item["sha"] };
        }
        if (best != null && (best.Size <= 0 || best.Size > 67108864))
            throw new InvalidDataException("Unexpected installer size");
        return best;
    }

    public byte[] Extract(byte[] data)
    {
        if (data.Length != Size) throw new InvalidDataException("Incomplete download");
        using (var hash = SHA1.Create())
        {
            // Git blob identifier from the repository listing.
            var header = Encoding.ASCII.GetBytes("blob " + Size + "\0");
            hash.TransformBlock(header, 0, header.Length, header, 0);
            hash.TransformFinalBlock(data, 0, data.Length);
            if (BitConverter.ToString(hash.Hash).Replace("-", "").ToLowerInvariant() != Sha)
                throw new InvalidDataException("Git blob mismatch");
        }
        using (var setup = AssemblyDefinition.ReadAssembly(new MemoryStream(data)))
        {
            var resource = setup.MainModule.Resources.OfType<EmbeddedResource>().Single(x => x.Name == "WKCoop.dll");
            var bytes = resource.GetResourceData();
            using (var dll = AssemblyDefinition.ReadAssembly(new MemoryStream(bytes)))
            {
                var attr = dll.MainModule.Types.SelectMany(t => t.CustomAttributes)
                    .Single(a => a.AttributeType.FullName == "BepInEx.BepInPlugin");
                if (dll.Name.Name != "WKCoop" || (string)attr.ConstructorArguments[0].Value != Id
                    || (string)attr.ConstructorArguments[2].Value != Version.ToString())
                    throw new InvalidDataException("Unexpected plugin or version");
            }
            return bytes;
        }
    }
}
