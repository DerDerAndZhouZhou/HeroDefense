using System;
using System.Collections.Generic;
using GuardBridge.Core.Approach;
using UnityEngine;

namespace GuardBridge.Runtime
{
    public sealed class ApproachDepthPresenter : MonoBehaviour
    {
        private readonly List<GameObject> buffGroups = new List<GameObject>(3);
        private readonly List<TextMesh> buffLabels = new List<TextMesh>(6);

        private Sprite pixel;
        private GameObject valley;
        private GameObject fog;
        private GameObject cloudFar;
        private GameObject cloudMiddle;
        private GameObject cloudNear;
        private GameObject player;
        private GameObject secondaryPlayer;
        private GameObject carrier;
        private GameObject carrierWingLeft;
        private GameObject carrierWingRight;

        public bool ValleyFullyRevealed { get; private set; }

        public void Initialize(Sprite pixelSprite, Font font)
        {
            pixel = pixelSprite ?? throw new ArgumentNullException(nameof(pixelSprite));
            gameObject.name = "OpeningRoot";

            CreateBlock(
                "LeftWindRope",
                new Vector3(-1.5f, 0f, 2.7f),
                new Vector3(0.10f, 17.5f, 1f),
                new Color(0.58f, 0.95f, 0.91f, 0.86f),
                -15);
            CreateBlock(
                "RightWindRope",
                new Vector3(1.5f, 0f, 2.7f),
                new Vector3(0.10f, 17.5f, 1f),
                new Color(0.58f, 0.95f, 0.91f, 0.86f),
                -15);
            CreateBlock(
                "LeftCliff",
                new Vector3(-4.8f, 0f, 3.4f),
                new Vector3(2.0f, 20f, 1f),
                new Color(0.16f, 0.25f, 0.24f, 1f),
                -25);
            CreateBlock(
                "RightCliff",
                new Vector3(4.8f, 0f, 3.4f),
                new Vector3(2.0f, 20f, 1f),
                new Color(0.16f, 0.25f, 0.24f, 1f),
                -25);

            valley = CreateBlock(
                "ValleyBackdrop",
                new Vector3(0f, -4.2f, 3f),
                new Vector3(8.2f, 6.2f, 1f),
                new Color(0.25f, 0.46f, 0.34f, 1f),
                -20);
            CreateBlock(
                "ValleyRiver",
                new Vector3(0f, -4.3f, 2.5f),
                new Vector3(1.1f, 5.6f, 1f),
                new Color(0.24f, 0.70f, 0.78f, 1f),
                -19);

            cloudFar = CreateCloud("CloudFar", new Vector3(-2.2f, 3.8f, 1f), 5.4f, -12);
            cloudMiddle = CreateCloud("CloudMiddle", new Vector3(2.0f, 1.6f, 0f), 6.2f, -2);
            fog = CreateCloud("ValleyRevealFog", new Vector3(0f, -3.7f, -1f), 8.7f, 4);
            cloudNear = CreateCloud("CloudNear", new Vector3(-1.6f, -5.8f, -4f), 6.8f, 30);

            var thresholds = new[] { 0.25f, 0.50f, 0.75f };
            var leftLabels = new[] { "攻击x2", "人数增加", "攻击x2" };
            var rightLabels = new[] { "攻击+2", "攻击+2", "人数增加" };
            for (var groupIndex = 0; groupIndex < thresholds.Length; groupIndex++)
            {
                var group = new GameObject("BuffPair_" + (groupIndex + 1));
                group.transform.SetParent(transform, false);
                buffGroups.Add(group);
                CreateGem(group.transform, "LeftGem", -2.0f, font, leftLabels[groupIndex]);
                CreateGem(group.transform, "RightGem", 2.0f, font, rightLabels[groupIndex]);
            }

            carrier = CreateBlock(
                "CloudFeatherCarrier",
                new Vector3(0f, 1.0f, -5f),
                new Vector3(3.1f, 1.1f, 1f),
                new Color(0.82f, 0.92f, 0.76f, 1f),
                42);
            carrierWingLeft = CreateBlock(
                "CarrierWingLeft",
                new Vector3(-2.1f, 1.0f, -4.9f),
                new Vector3(2.7f, 0.55f, 1f),
                new Color(0.29f, 0.72f, 0.65f, 1f),
                41);
            carrierWingRight = CreateBlock(
                "CarrierWingRight",
                new Vector3(2.1f, 1.0f, -4.9f),
                new Vector3(2.7f, 0.55f, 1f),
                new Color(0.29f, 0.72f, 0.65f, 1f),
                41);
            player = CreateBlock(
                "PlayerBack",
                new Vector3(0f, -0.1f, -6f),
                new Vector3(1.25f, 1.9f, 1f),
                new Color(0.08f, 0.24f, 0.37f, 1f),
                45);
            CreateText(
                "BackDirection",
                player.transform,
                "▼",
                font,
                82,
                Color.white,
                new Vector3(0f, -0.1f, -0.2f),
                46);
            secondaryPlayer = CreateBlock(
                "SecondFlyingPlayer",
                new Vector3(0f, -0.1f, -6f),
                new Vector3(1.0f, 1.55f, 1f),
                new Color(0.08f, 0.24f, 0.37f, 1f),
                45);
            CreateText(
                "SecondBackDirection",
                secondaryPlayer.transform,
                "▼",
                font,
                72,
                Color.white,
                new Vector3(0f, -0.1f, -0.2f),
                46);
            secondaryPlayer.SetActive(false);
        }

        public void Sync(
            double progress,
            ApproachLane lane,
            IReadOnlyList<string> collectedBuffIds,
            float elapsed)
        {
            var playerScale = (float)ApproachDepthModel.GetVisualScale(progress);
            var laneX = lane == ApproachLane.Left ? -1.5f : 1.5f;
            var y = Mathf.Lerp(3.8f, -3.5f, (float)progress);
            var twoPeople = ContainsBuff(collectedBuffIds, "people_plus_1");
            var peopleOffset = twoPeople ? 0.42f * playerScale : 0f;
            player.transform.localPosition = new Vector3(
                laneX - peopleOffset,
                y - 0.75f,
                -6f);
            secondaryPlayer.SetActive(twoPeople);
            if (twoPeople)
            {
                secondaryPlayer.transform.localPosition = new Vector3(
                    laneX + peopleOffset,
                    y - 0.75f,
                    -6f);
            }
            carrier.transform.localPosition = new Vector3(laneX, y + 0.65f, -5f);
            carrierWingLeft.transform.localPosition = new Vector3(
                laneX - 2.1f * playerScale,
                y + 0.65f,
                -4.9f);
            carrierWingRight.transform.localPosition = new Vector3(
                laneX + 2.1f * playerScale,
                y + 0.65f,
                -4.9f);
            var peopleScale = twoPeople ? 0.82f : 1f;
            player.transform.localScale =
                new Vector3(1.25f, 1.9f, 1f) * playerScale * peopleScale;
            secondaryPlayer.transform.localScale =
                new Vector3(1.0f, 1.55f, 1f) * playerScale;
            carrier.transform.localScale = new Vector3(3.1f, 1.1f, 1f) * playerScale;
            carrierWingLeft.transform.localScale = new Vector3(2.7f, 0.55f, 1f) * playerScale;
            carrierWingRight.transform.localScale = new Vector3(2.7f, 0.55f, 1f) * playerScale;

            var thresholds = new[] { 0.25d, 0.50d, 0.75d };
            for (var index = 0; index < buffGroups.Count; index++)
            {
                var passed = progress + 0.000001d >= thresholds[index];
                buffGroups[index].SetActive(!passed);
                if (passed)
                {
                    continue;
                }

                var relative = Math.Min(1d, progress / thresholds[index]);
                var scale = (float)ApproachDepthModel.GetVisualScale(relative);
                buffGroups[index].transform.localPosition = new Vector3(
                    0f,
                    Mathf.Lerp(4.8f, -1.3f, (float)relative),
                    -3f);
                buffGroups[index].transform.localScale = Vector3.one * scale;
            }

            MoveCloud(cloudFar, ApproachDepthModel.GetCloudOffset(CloudDepthLayer.Far, elapsed), -2.2f);
            MoveCloud(cloudMiddle, ApproachDepthModel.GetCloudOffset(CloudDepthLayer.Middle, elapsed), 2.0f);
            MoveCloud(cloudNear, ApproachDepthModel.GetCloudOffset(CloudDepthLayer.Near, elapsed), -1.6f);

            var fogAlpha = (float)ApproachDepthModel.GetValleyFogAlpha(progress);
            SetAlpha(fog, fogAlpha);
            ValleyFullyRevealed = fogAlpha <= 0.001f;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private GameObject CreateCloud(
            string name,
            Vector3 position,
            float width,
            int order)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = position;
            var color = new Color(0.92f, 0.95f, 0.96f, 0.86f);
            CreateBlock(
                name + "_Left",
                new Vector3(-width * 0.28f, 0f, 0f),
                new Vector3(width * 0.44f, 0.72f, 1f),
                color,
                order,
                root.transform);
            CreateBlock(
                name + "_Center",
                new Vector3(0f, 0.18f, 0f),
                new Vector3(width * 0.46f, 1.02f, 1f),
                color,
                order,
                root.transform);
            CreateBlock(
                name + "_Right",
                new Vector3(width * 0.28f, -0.04f, 0f),
                new Vector3(width * 0.42f, 0.66f, 1f),
                color,
                order,
                root.transform);
            return root;
        }

        private void CreateGem(
            Transform parent,
            string name,
            float x,
            Font font,
            string label)
        {
            var gem = CreateBlock(
                name,
                Vector3.zero,
                new Vector3(1.1f, 1.1f, 1f),
                new Color(0.20f, 0.88f, 0.80f, 1f),
                22,
                parent);
            gem.transform.localPosition = new Vector3(x, 0f, 0f);
            gem.transform.localEulerAngles = new Vector3(0f, 0f, 45f);
            var core = CreateBlock(
                name + "Core",
                Vector3.zero,
                new Vector3(0.52f, 0.52f, 1f),
                new Color(0.82f, 1f, 0.94f, 1f),
                23,
                gem.transform);
            core.transform.localEulerAngles = new Vector3(0f, 0f, -45f);
            var text = CreateText(
                name + "Label",
                gem.transform,
                label,
                font,
                34,
                Color.white,
                new Vector3(0f, 0f, -0.2f),
                24);
            buffLabels.Add(text);
        }

        private GameObject CreateBlock(
            string name,
            Vector3 position,
            Vector3 scale,
            Color color,
            int order,
            Transform parent = null)
        {
            var block = new GameObject(name);
            block.transform.SetParent(parent == null ? transform : parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = scale;
            var renderer = block.AddComponent<SpriteRenderer>();
            renderer.sprite = pixel;
            renderer.color = color;
            renderer.sortingOrder = order;
            return block;
        }

        private static TextMesh CreateText(
            string name,
            Transform parent,
            string value,
            Font font,
            int size,
            Color color,
            Vector3 position,
            int order)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            var mesh = root.AddComponent<TextMesh>();
            mesh.text = value;
            mesh.font = font;
            mesh.fontSize = size;
            mesh.characterSize = 0.035f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            var renderer = mesh.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material;
            renderer.sortingOrder = order;
            return mesh;
        }

        private static void MoveCloud(GameObject cloud, double offset, float originX)
        {
            var wrapped = Mathf.Repeat((float)offset, 12f) - 6f;
            var position = cloud.transform.localPosition;
            position.x = originX + wrapped;
            cloud.transform.localPosition = position;
        }

        private static void SetAlpha(GameObject target, float alpha)
        {
            var renderers = target.GetComponentsInChildren<SpriteRenderer>();
            for (var index = 0; index < renderers.Length; index++)
            {
                var color = renderers[index].color;
                color.a = alpha;
                renderers[index].color = color;
            }
        }

        private static bool ContainsBuff(
            IReadOnlyList<string> collectedBuffIds,
            string buffId)
        {
            for (var index = 0; index < collectedBuffIds.Count; index++)
            {
                if (collectedBuffIds[index] == buffId)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
