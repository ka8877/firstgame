using System;
using PathOfDawn.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PathOfDawn.Presentation
{
    public sealed partial class GospelPilgrimageUi
    {
        public void ShowVisitTable(GospelVisitSupplies table, Camera view, bool packed,
            Action<GospelVisitSupply> choose, Action depart, Action back)
        {
            Begin("visit-pack", true, false);
            VisitHeader("갈릴리 나사렛");
            if (packed)
            {
                B(layer, "산길로 출발", 878, 594, 326, 82, depart, true, true).Select();
                return;
            }
            var tray = Panel(layer, "Visit travel choices", 68, 580, 1144, 102, new Color(.06f,.1f,.13f,.84f), true);
            Text(tray, "산길에 무엇을 챙길까요?", 28, 20, 442, 62, 28, White, TextAlignmentOptions.MidlineLeft);
            var bread = B(tray, "납작빵 챙기기", 492, 12, 294, 78, () => choose(GospelVisitSupply.Bread), true, true);
            B(tray, "물병 챙기기", 810, 12, 305, 78, () => choose(GospelVisitSupply.Water));
            bread.Select();
            B(layer, "돌아가기", 52, 112, 166, 62, back);

            var keys = layer.gameObject.AddComponent<GospelVisitChoiceInput>();
            keys.Choose = choose;
            foreach (var supply in new[] { GospelVisitSupply.Bread, GospelVisitSupply.Water })
            {
                var hotspot = Rect(layer, "Visit item " + supply, 0, 0, 126, 116);
                hotspot.pivot = new Vector2(.5f,.5f);
                var hit = hotspot.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                var button = hotspot.gameObject.AddComponent<Button>();
                button.targetGraphic = hit;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                var choice = supply;
                button.onClick.AddListener(() => choose(choice));
                var anchor = hotspot.gameObject.AddComponent<GospelVisitItemAnchor>();
                anchor.Initialize(layer, hotspot, view, table.Grip(supply));
            }
        }

        public void ShowVisitAction(string location, Action finish)
        {
            Begin("visit-action", true, false);
            VisitHeader(location);
            B(layer, "동작 건너뛰기", 954, 613, 264, 69, finish);
        }

        void VisitHeader(string place)
        {
            var shade = Rect(layer, "Visit location shade", 0, 0, 1280, 124).gameObject.AddComponent<DawnGradient>();
            shade.vertical = true;
            shade.left = new Color(.04f,.06f,.07f,0);
            shade.right = new Color(.04f,.06f,.07f,.73f);
            shade.raycastTarget = false;
            Text(layer, place, 53, 38, 640, 49, 27, White);
            B(layer, "성경", 1080, 24, 145, 62, OnRead);
        }
    }

    internal sealed class GospelVisitChoiceInput : MonoBehaviour
    {
        public Action<GospelVisitSupply> Choose;
        void Update()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame)
                Choose?.Invoke(GospelVisitSupply.Bread);
            else if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame)
                Choose?.Invoke(GospelVisitSupply.Water);
        }
    }

    internal sealed class GospelVisitItemAnchor : MonoBehaviour
    {
        RectTransform parentRect, hit;
        Camera view;
        Transform target;

        public void Initialize(RectTransform canvas, RectTransform area, Camera camera, Transform grip)
        {
            parentRect = canvas; hit = area; view = camera; target = grip;
            LateUpdate();
        }

        void LateUpdate()
        {
            if (target == null || view == null) return;
            Vector3 screen = view.WorldToScreenPoint(target.position);
            if (screen.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect,
                    screen, null, out var point)) hit.position = parentRect.TransformPoint(point);
        }
    }
}
