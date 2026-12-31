#!/usr/bin/env python3
"""Catch the binding bugs Unity does not report.

Unity silently ignores material.SetFloat("_Foo", ...) when the shader never
declares _Foo: no warning, no error, the shader just reads 0. That is exactly
how the room depth-of-field pass shipped reading a zero strength, and how a
renamed pass index turns a blit into a no-op. This checker reads the grade
driver and the grade shader together and fails when:

  * the driver sets a uniform the shader does not declare,
  * the driver blits a pass index the shader does not have,
  * a pass block is missing its vertex/fragment pragma,
  * braces or parentheses do not balance inside a pass.

Run: python3 Tools/CI/check_shader_bindings.py
"""

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SHADER = ROOT / "Assets/Resources/OpeningGrade.shader"
DRIVER = ROOT / "Assets/Scripts/Cinematics/OpeningGrade.cs"

# Samplers Unity itself provides to an image effect.
BUILTIN = {
    "_MainTex", "_MainTex_TexelSize", "_ScreenParams", "_Time",
    "_CameraDepthTexture", "_CameraDepthNormalsTexture", "_ProjectionParams",
    "_WorldSpaceCameraPos",
}


def shader_uniforms(text):
    names = set()
    # Properties block: _Name ("Label", Type) = value
    props = re.search(r"Properties\s*\{(.*?)\n    \}", text, re.S)
    if props:
        names.update(re.findall(r"^\s*(_\w+)\s*\(", props.group(1), re.M))
    # Uniform declarations: "float _A, _B;" / "sampler2D _Tex;"
    # Only the declarator list counts: a local "float coc = f(_FocusDepth);"
    # mentions a uniform without declaring it.
    for decl in re.findall(r"^\s*(?:float|half|float2|float3|float4|sampler2D|samplerCUBE)\s+([^=;]+);", text, re.M):
        for name in re.findall(r"_\w+", decl):
            names.add(name)
    return names


def driver_sets(text):
    return sorted(set(re.findall(r'Set(?:Float|Vector|Color|Texture|Int|Matrix)\s*\(\s*"(_\w+)"', text)))


def driver_passes(text):
    """Pass indices passed to Graphics.Blit, plus the literal stage comments."""
    indices = set()
    for match in re.findall(r"Graphics\.Blit\s*\([^;]*?,\s*material\s*,\s*(\d+)\s*\)", text, re.S):
        indices.add(int(match))
    return indices


def unused_uniforms(text):
    """Uniforms the shader declares and then never reads.

    A declared-but-unread uniform is the mirror image of the missing-property bug:
    the driver tunes it, the shader ignores it, and the picture never changes.
    Counts exclude the Properties block and the declaration itself, so a live
    uniform always has at least one read left over.
    """
    props = re.search(r"Properties\s*\{(.*?)\n    \}", text, re.S)
    body = text[props.end():] if props else text
    # A uniform named only in a comment is still dead; strip comments first so a
    # "// _Foo does X" note cannot hide the bug it describes.
    body = re.sub(r"/\*.*?\*/", "", body, flags=re.S)
    body = re.sub(r"//[^\n]*", "", body)
    declared = set()
    for decl in re.findall(r"^\s*(?:float|half|float2|float3|float4|sampler2D|samplerCUBE)\s+([^=;]+);", body, re.M):
        declared.update(re.findall(r"_\w+", decl))
    reads = {}
    for name in declared:
        # One hit is the declaration line itself.
        reads[name] = len(re.findall(r"(?<![\w])" + re.escape(name) + r"(?![\w])", body))
    return sorted(name for name, count in reads.items() if count < 2)


def pass_blocks(text):
    """Split the SubShader into pass bodies, ignoring the word inside comments."""
    body = text[text.index("SubShader"):]
    blocks = []
    depth = 0
    start = None
    for match in re.finditer(r"\bPass\b|CGPROGRAM|ENDCG|[{}]", body):
        token = match.group(0)
        if token == "{":
            depth += 1
        elif token == "}":
            depth -= 1
        elif token == "Pass" and depth == 1:
            start = match.start()
        elif token == "ENDCG" and start is not None:
            blocks.append(body[start:match.start()])
            start = None
    return blocks


def balance(text, opener, closer):
    return text.count(opener) - text.count(closer)


def main():
    shader_text = SHADER.read_text()
    driver_text = DRIVER.read_text()
    problems = []

    uniforms = shader_uniforms(shader_text)
    for name in driver_sets(driver_text):
        if name in BUILTIN or name in uniforms:
            continue
        problems.append(f"{name}: set by OpeningGrade.cs but never declared in the shader")

    blocks = pass_blocks(shader_text)
    indices = driver_passes(driver_text)
    if not blocks:
        problems.append("no pass blocks found in the shader")
    for index in sorted(indices):
        if index >= len(blocks):
            problems.append(f"Graphics.Blit uses pass {index} but the shader has {len(blocks)} passes")
    for index, block in enumerate(blocks):
        if "#pragma vertex" not in block or "#pragma fragment" not in block:
            problems.append(f"pass {index}: missing a vertex or fragment pragma")
        # The block runs from the Pass keyword to ENDCG, so it carries the pass's
        # own opening brace and none of its closing brace.
        if balance(block, "{", "}") != 1:
            problems.append(f"pass {index}: unbalanced braces")
        if balance(block, "(", ")"):
            problems.append(f"pass {index}: unbalanced parentheses")

    print(f"shader passes: {len(blocks)}")
    print(f"driver pass indices: {sorted(indices)}")
    print(f"uniforms declared: {len(uniforms)}  set by driver: {len(driver_sets(driver_text))}")
    for name in unused_uniforms(shader_text):
        problems.append(f"{name}: declared in the shader but never read")
    if problems:
        print("\nFAILED", file=sys.stderr)
        for problem in problems:
            print("  " + problem, file=sys.stderr)
        return 1
    print("SHADER BINDINGS OK")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
