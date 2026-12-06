using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[RequireComponent(typeof(Image))]
public class RoundedImages : BaseMeshEffect
{
    [Range(0f, 200f)]
    public float cornerRadius = 25f;

    [Range(2, 32)]
    public int cornerSegments = 12;

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || vh.currentVertCount == 0)
            return;

        Image image = GetComponent<Image>();

        Rect rect = image.GetPixelAdjustedRect();

        float radius = Mathf.Clamp(
            cornerRadius, 0,
            Mathf.Min(rect.width, rect.height) / 2f
        );

        Vector4 uv = image.overrideSprite != null
            ? UnityEngine.Sprites.DataUtility.GetOuterUV(
                image.overrideSprite)
            : new Vector4(0, 0, 1, 1);

        vh.Clear();

        AddVertex(vh, rect.center, rect, uv);

        Vector2[] centers =
        {
            new Vector2(rect.xMax - radius, rect.yMax - radius),
            new Vector2(rect.xMin + radius, rect.yMax - radius),
            new Vector2(rect.xMin + radius, rect.yMin + radius),
            new Vector2(rect.xMax - radius, rect.yMin + radius)
        };

        for (int corner = 0; corner < 4; corner++)
        {
            for (int i = 0; i <= cornerSegments; i++)
            {
                float angle = (corner * 90f +
                    i * 90f / cornerSegments) * Mathf.Deg2Rad;

                Vector2 position = centers[corner] +
                    new Vector2(
                        Mathf.Cos(angle),
                        Mathf.Sin(angle)
                    ) * radius;

                AddVertex(vh, position, rect, uv);
            }
        }

        int count = vh.currentVertCount;

        for (int i = 1; i < count; i++)
        {
            int next = i + 1;

            if (next == count)
                next = 1;

            vh.AddTriangle(0, next, i);
        }
    }

    private void AddVertex(
        VertexHelper vh,
        Vector2 position,
        Rect rect,
        Vector4 uv)
    {
        UIVertex vertex = UIVertex.simpleVert;

        vertex.position = position;
        vertex.color = graphic.color;

        vertex.uv0 = new Vector2(
            Mathf.Lerp(uv.x, uv.z,
                Mathf.InverseLerp(rect.xMin, rect.xMax, position.x)),
            Mathf.Lerp(uv.y, uv.w,
                Mathf.InverseLerp(rect.yMin, rect.yMax, position.y))
        );

        vh.AddVert(vertex);
    }

    public void SetRadius(float radius)
    {
        cornerRadius = radius;
        graphic.SetVerticesDirty();
    }
}