using System;
using System.Collections.Generic;
using UnityEngine;

namespace Escape.MovementPrototype
{
    /// <summary>
    /// 카메라 뒤에 원경·중경·근경 배경을 서로 다른 속도로 반복해 깐다. 각 층은 카메라 위치에 따라 구역 그림을 바꾸고,
    /// 구역이 바뀌는 타일에는 두 구역의 소품이 함께 보이는 연결 그림을 써서 화면을 자르지 않고 넘어간다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ParallaxBackdrop : MonoBehaviour
    {
        [Serializable]
        public sealed class Zone
        {
            [Tooltip("카메라 중심이 이 월드 X에 오면 이 구역 그림이 화면 중앙에 온다.")]
            public float startX;
            public Sprite sprite;
            [Tooltip("앞 구역에서 이 구역으로 넘어가는 타일에 쓸 그림. 비워 두면 구역 그림을 그대로 쓴다.")]
            public Sprite transitionIn;
        }

        [Serializable]
        public sealed class Layer
        {
            public string name = "Layer";
            [Tooltip("0에 가까울수록 멀리 있어 천천히 움직이고, 1이면 월드와 함께 움직인다.")]
            [Range(0.02f, 1f)] public float scrollFactor = 0.2f;
            public int sortingOrder = -20;
            public float height;
            public Color tint = Color.white;
            public Zone[] zones = Array.Empty<Zone>();
        }

        [SerializeField] private Camera viewCamera;
        [Tooltip("배경 그림 한 장의 월드 너비. 640px, 32 PPU 그림은 20이다.")]
        [SerializeField, Min(1f)] private float tileWidth = 20f;
        [SerializeField] private Layer[] layers = Array.Empty<Layer>();

        private readonly List<SpriteRenderer[]> tiles = new();

        private void Awake()
        {
            float viewWidth = viewCamera.orthographicSize * 2f * Mathf.Max(viewCamera.aspect, 21f / 9f);
            int count = Mathf.CeilToInt(viewWidth / tileWidth) + 2;
            foreach (Layer layer in layers)
            {
                var holder = new GameObject(layer.name).transform;
                holder.SetParent(transform, false);
                var row = new SpriteRenderer[count];
                for (int i = 0; i < count; i++)
                {
                    var tile = new GameObject($"{layer.name} {i}").AddComponent<SpriteRenderer>();
                    tile.transform.SetParent(holder, false);
                    tile.sortingOrder = layer.sortingOrder;
                    tile.color = layer.tint;
                    row[i] = tile;
                }

                tiles.Add(row);
            }
        }

        private void LateUpdate()
        {
            float cameraX = viewCamera.transform.position.x;
            for (int l = 0; l < layers.Length; l++)
            {
                Layer layer = layers[l];
                SpriteRenderer[] row = tiles[l];
                // Layer coordinate u sits at world x = u + cameraX * (1 - factor), so the screen centre shows u = cameraX * factor.
                float centre = cameraX * layer.scrollFactor;
                int first = Mathf.FloorToInt(centre / tileWidth) - row.Length / 2;
                for (int i = 0; i < row.Length; i++)
                {
                    int index = first + i;
                    float tileCentre = (index + 0.5f) * tileWidth;
                    SpriteRenderer tile = row[i];
                    tile.transform.localPosition = new Vector3(tileCentre - centre, layer.height, 0f);
                    tile.sprite = GetTileSprite(layer, index);
                }
            }
        }

        private Sprite GetTileSprite(Layer layer, int index)
        {
            int zone = GetZone(layer, index);
            if (zone < 0)
            {
                return null;
            }

            Zone current = layer.zones[zone];
            if (zone > 0 && current.transitionIn != null && GetZone(layer, index - 1) < zone)
            {
                return current.transitionIn;
            }

            return current.sprite;
        }

        private int GetZone(Layer layer, int index)
        {
            // A tile belongs to the zone where the camera stands when that tile reaches the screen centre.
            float cameraX = (index + 0.5f) * tileWidth / layer.scrollFactor;
            int zone = layer.zones.Length > 0 ? 0 : -1;
            for (int z = 1; z < layer.zones.Length; z++)
            {
                if (cameraX >= layer.zones[z].startX)
                {
                    zone = z;
                }
            }

            return zone;
        }
    }
}
