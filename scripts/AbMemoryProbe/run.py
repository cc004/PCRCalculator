"""Run the AB regressions without a database, Unity installation or game CDN."""
from pathlib import Path
import subprocess
import tempfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
SERVER = ROOT / "PCRCalculatorServer" / "PCRCalculatorServer.csproj"
LOADER = ROOT / "Assets" / "Scrips" / "PCRCalcularor" / "ABExTool.cs"


def build(folder, name):
    # Add the probe to an isolated build so it can access the internal server shim.
    # For the client test only ABExTool uses the Unity code path.
    folder.mkdir()
    override = ""
    if name == "Client":
        (folder / "ABExTool.cs").write_text(
            "#define UNITY_5_3_OR_NEWER\n#undef ENABLE_THREADING\n#undef DONT_USE_EX\n"
            + LOADER.read_text(encoding="utf-8-sig"), encoding="utf-8")
        override = """
          <PackageReference Remove="AssetsTools.NET" />
          <Reference Include="AssetsTools.NET">
            <HintPath>../Assets/Packages/AssetsTools.NET.3.0.0/lib/net40/AssetsTools.NET.dll</HintPath>
          </Reference>
          <Compile Remove="../Assets/Scrips/PCRCalcularor/ABExTool.cs" />
          <Compile Include="$(MSBuildThisFileDirectory)ABExTool.cs" />"""
    targets = folder / "probe.targets"
    targets.write_text(f"""<Project>
      <PropertyGroup><StartupObject>AbMemoryProbe</StartupObject></PropertyGroup>
      <ItemGroup>
        <Compile Include="$(MSBuildProjectDirectory)/../scripts/AbMemoryProbe/{name}.cs" />
        {override}
      </ItemGroup>
    </Project>""", encoding="utf-8")
    subprocess.run(["dotnet", "build", str(SERVER), "-c", "Release", "--artifacts-path", str(folder),
                    "-p:CustomAfterMicrosoftCommonTargets=" + str(targets),
                    "-p:NuGetAudit=false", "-clp:ErrorsOnly"], check=True, cwd=ROOT)
    return folder / "bin" / "PCRCalculatorServer" / "release" / "PCRCalculatorServer.dll"


if __name__ == "__main__":
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        client = build(root / "client", "Client")
        subprocess.run(["dotnet", str(client)], cwd=client.parent, check=True, timeout=90)
