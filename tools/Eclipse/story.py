"""Recover the prior Story Mode DLC from changed RPF sectors, without editing the source."""
import hashlib
from pathlib import Path
import zlib

ROOT = Path(__file__).resolve().parents[2]
STORY = ROOT / "artifacts/eclipse-story.rpf"
STORY_SHA = "b8ac7f2d3f8ee7e8441f0b071c662ed423cbc03f1f3da42fdbf73cb7f6c4b8f7"

def restore():
    data = bytearray((ROOT / "eclipse_hosptial/dlc.rpf").read_bytes())
    blocks = zlib.decompress(Path(__file__).with_name("story.blocks.zlib").read_bytes())
    for i in range(0, len(blocks), 516):
        offset = int.from_bytes(blocks[i:i+4], "little")
        data[offset:offset+512] = blocks[i+4:i+516]
    if hashlib.sha256(data).hexdigest() != STORY_SHA:
        raise ValueError("Story Mode DLC mismatch")
    from consulting import reposition
    reposition(data)
    STORY.write_bytes(data)
    STORY.with_suffix(".sha256").write_text(hashlib.sha256(data).hexdigest())

if __name__ == "__main__":
    restore()
