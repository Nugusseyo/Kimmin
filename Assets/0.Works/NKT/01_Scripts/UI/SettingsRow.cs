using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>세팅 화면의 한 줄. 내용(<see cref="SettingsOption"/>)을 갈아 끼우며 모든 탭에서 같이 쓴다.</summary>
    public class SettingsRow : MonoBehaviour, IPointerMoveHandler, IPointerDownHandler, IDragHandler
    {
        [SerializeField] private GameObject highlight;
        [SerializeField] private TMP_Text label;

        [Header("게이지")]
        [SerializeField] private RectTransform gauge;
        [SerializeField] private Image[] blocks;
        [SerializeField] private TMP_Text number;

        [Header("켬/끔")]
        [SerializeField] private Image toggleCard;
        [SerializeField] private TMP_Text toggleText;

        [Header("여러 개 중 고르기")]
        [SerializeField] private RectTransform choice;
        [SerializeField] private TMP_Text choiceText;
        [SerializeField] private Image[] arrows;
        [SerializeField, Tooltip("누르면 목록이 펼쳐진다는 표시")] private Image listArrow;

        [Header("색")]
        [SerializeField] private Color ink = Color.black;
        [SerializeField] private Color paper = Color.white;
        [SerializeField, Tooltip("고른 줄의 빈 게이지 칸에 곱하는 색")] private Color blockOffSelected = Color.gray;

        [Header("그림 (켜진 쪽은 SettingsTheme에서)")]
        [SerializeField] private Sprite cardOff;
        [SerializeField] private Sprite blockOff;

        private SettingsScreen screen;
        private SettingsTheme theme;
        private int index;
        private bool selected;
        private Matrix4x4 gaugeAtPress;
        private SettingsOption pressed; // 누른 순간의 항목. 끄는 중에 탭이 바뀌면 달라진다

        public SettingsOption Option { get; private set; }

        public void Bind(SettingsScreen owner, int rowIndex, SettingsOption option, SettingsTheme tabTheme)
        {
            screen = owner;
            theme = tabTheme;
            index = rowIndex;
            Option = option;
            gameObject.SetActive(option != null);
            if (option == null) return;

            label.text = option.Label;
            gauge.gameObject.SetActive(option.Kind == SettingsOptionKind.Gauge);
            number.gameObject.SetActive(option.Kind == SettingsOptionKind.Gauge);
            toggleCard.gameObject.SetActive(option.Kind == SettingsOptionKind.Toggle);
            bool isList = option.Kind == SettingsOptionKind.List;
            choice.gameObject.SetActive(isList || option.Kind == SettingsOptionKind.Choice);
            listArrow.gameObject.SetActive(isList);
            foreach (Image arrow in arrows) arrow.gameObject.SetActive(!isList);
            Refresh();
        }

        public void SetSelected(bool value)
        {
            selected = value;
            highlight.SetActive(value);
            if (Option != null) Refresh();
        }

        public void Refresh()
        {
            Color front = selected ? ink : paper;
            label.color = front;
            switch (Option.Kind)
            {
                case SettingsOptionKind.Gauge:
                    number.text = Option.Text;
                    number.color = front;
                    for (int i = 0; i < blocks.Length; i++)
                    {
                        bool on = i < Option.Value;
                        blocks[i].sprite = on ? theme.block : blockOff;
                        blocks[i].color = !on && selected ? blockOffSelected : Color.white;
                    }
                    break;
                case SettingsOptionKind.Toggle:
                    toggleText.text = Option.Text;
                    toggleText.color = Option.Value != 0 ? theme.cardText : paper;
                    toggleCard.sprite = Option.Value != 0 ? theme.card : cardOff;
                    break;
                default:
                    choiceText.text = Option.Text;
                    choiceText.color = front;
                    listArrow.color = front;
                    foreach (Image arrow in arrows) arrow.color = front;
                    break;
            }
        }

        /// <summary>값이 바뀐 순간의 반응.</summary>
        public void PlayChange()
        {
            Transform target = Option.Kind switch
            {
                SettingsOptionKind.Gauge => number.transform,
                SettingsOptionKind.Toggle => toggleCard.transform,
                _ => choiceText.transform,
            };
            target.DOKill(true);
            target.DOPunchScale(Vector3.one * 0.16f, 0.18f, 8, 0.6f).SetUpdate(true).SetLink(target.gameObject);
        }

        public void OnPointerMove(PointerEventData e)
        {
            if (e.dragging) return;
            bool wasSelected = selected;
            screen.Select(index);
            if (!wasSelected && selected && e.IsPointerMoving()) JJM.UI.UiClickSound.Hover(); // 게이지를 끄는 동안 옆줄로 넘어가지 않게
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            pressed = Option;
            screen.Select(index);
            // 끄는 동안 화면이 흔들려도 값이 튀지 않도록 누른 순간의 위치를 기준으로 잰다
            screen.StopShake();
            gaugeAtPress = gauge.worldToLocalMatrix;
            switch (Option.Kind)
            {
                case SettingsOptionKind.Gauge:
                    DragGauge(e);
                    break;
                case SettingsOptionKind.Toggle:
                case SettingsOptionKind.List:
                    screen.StepSelected(1);
                    break;
                default:
                    screen.StepSelected(LocalX(choice, e) < 0.5f ? -1 : 1);
                    break;
            }
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || Option != pressed) return;
            if (Option.Kind != SettingsOptionKind.Gauge) return;
            screen.Select(index); // 끄는 중에 키보드로 줄을 옮겼어도 잡고 있는 줄을 바꾼다
            DragGauge(e);
        }

        private void DragGauge(PointerEventData e)
        {
            // 이름을 눌러 줄만 고를 때 값이 0이 되지 않도록, 게이지 근처에서 시작한 조작만 받는다
            if (GaugeX(e.pressPosition) < -0.08f) return;
            screen.SetSelectedValue(Mathf.CeilToInt(GaugeX(e.position) * blocks.Length));
        }

        // 왼쪽 끝이 0, 오른쪽 끝이 1. Overlay 캔버스라 화면 좌표가 곧 월드 좌표다
        private float GaugeX(Vector2 position) => (gaugeAtPress.MultiplyPoint3x4(position).x - gauge.rect.xMin) / gauge.rect.width;

        private static float LocalX(RectTransform area, PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out Vector2 local);
            return (local.x - area.rect.xMin) / area.rect.width;
        }
    }
}
