"""Optional external check using ezdxf 1.4.5. Run from the repository root."""
from pathlib import Path
import sys
import ezdxf


def verify(name, expected_labels):
    doc = ezdxf.readfile(Path("build") / (name + ".dxf"))
    report = doc.audit()
    assert not report.errors and not report.fixes
    space = doc.modelspace()
    assert len(space) == 5 + expected_labels
    assert len(space.query("TEXT")) == expected_labels
    lines = space.query("LINE")
    corners = [(0, 0), (5000, 0), (5000, 4000), (0, 4000)]
    expected = {frozenset((p, corners[(i + 1) % 4])) for i, p in enumerate(corners)}
    actual = {frozenset((tuple(e.dxf.start)[:2], tuple(e.dxf.end)[:2])) for e in lines}
    assert expected == actual
    circle, = space.query("CIRCLE")
    assert tuple(circle.dxf.center) == (2500, 2000, 0)
    assert circle.dxf.radius == 300
    print(name, "verified")


verify("example", 1)
if "--live" in sys.argv:
    verify("live", 0)
