"""Validate independent application versions without third-party dependencies."""
import json
import os
from pathlib import Path
import re
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
SEMVER = re.compile(
    r"(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)"
    r"(?:-((?:0|[1-9]\d*|\d*[A-Za-z-][0-9A-Za-z-]*)(?:\.(?:0|[1-9]\d*|\d*[A-Za-z-][0-9A-Za-z-]*))*))?"
    r"(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?"
)


def validate():
    api = ROOT / "apps/VolumePilot.HQ.Api"
    web = ROOT / "apps/VolumePilot.HQ.Web"
    api_version = ET.parse(api / "VolumePilot.HQ.Api.csproj").findtext("./PropertyGroup/Version")
    web_version = json.loads((web / "package.json").read_text())["version"]
    lock = json.loads((web / "package-lock.json").read_text())
    assert lock["version"] == web_version == lock["packages"][""]["version"], "Web lockfile version differs"
    for name, folder, version in [("hq-api", api, api_version), ("hq-web", web, web_version)]:
        assert version and SEMVER.fullmatch(version), f"Invalid {name} semantic version: {version}"
        assert re.search(rf"^## {re.escape(version)}(?:\s|$)", (folder / "CHANGELOG.md").read_text(), re.M), f"Missing {name} changelog"
        tag = os.environ.get("GITHUB_REF", "")
        prefix = f"refs/tags/{name}/v"
        if tag.startswith(prefix):
            assert tag.removeprefix(prefix) == version, f"{name} release tag differs from source version"
        print(f"{name}: {version} OK")


if __name__ == "__main__":
    validate()
