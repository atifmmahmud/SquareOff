using KickOff.Core;
using KickOff.View;
using NUnit.Framework;
using UnityEngine;

namespace KickOff.Tests.EditMode
{
    public class PointerToCellTests
    {
        [Test]
        public void EveryCellCentreMapsBackToItsCell()
        {
            for (byte i = 0; i < Cell.Count; i++)
            {
                Cell cell = Cell.FromByte(i);
                Assert.That(BoardLayout.WorldToCell(BoardLayout.CellToWorld(cell)), Is.EqualTo((Cell?)cell));
            }
        }

        [TestCase(-3f, -4f, "a1")]
        [TestCase(2.999f, 3.999f, "f8")]
        [TestCase(-2f, -3f, "b2")]
        [TestCase(-2.001f, -3.001f, "a1")]
        public void APointOnATileEdgeBelongsToOneCell(float x, float y, string cell)
        {
            Assert.That(BoardLayout.WorldToCell(new Vector2(x, y)), Is.EqualTo((Cell?)Cell.Parse(cell)));
        }

        [TestCase(-3.001f, 0f)]
        [TestCase(3f, 0f)]
        [TestCase(0f, -4.001f)]
        [TestCase(0f, 4f)]
        [TestCase(float.NaN, 0f)]
        [TestCase(0f, float.PositiveInfinity)]
        public void APointOffThePitchHasNoCell(float x, float y)
        {
            Assert.That(BoardLayout.WorldToCell(new Vector2(x, y)), Is.Null);
        }

        [Test]
        public void ScreenPixelsMapThroughTheCamera()
        {
            // A 600 x 800 view of a 6 x 8 unit area: 100 pixels a cell, a1 bottom left.
            var target = new RenderTexture(600, 800, 0);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            try
            {
                camera.orthographic = true;
                camera.orthographicSize = 4f;
                camera.transform.position = new Vector3(0f, 0f, -10f);
                camera.targetTexture = target;

                Assert.That(BoardLayout.ScreenToCell(camera, new Vector2(50f, 50f)), Is.EqualTo((Cell?)Cell.Parse("a1")));
                Assert.That(BoardLayout.ScreenToCell(camera, new Vector2(250f, 350f)), Is.EqualTo((Cell?)Cell.Parse("c4")));
                Assert.That(BoardLayout.ScreenToCell(camera, new Vector2(601f, 50f)), Is.Null);
            }
            finally
            {
                camera.targetTexture = null;
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(target);
            }
        }
    }
}
