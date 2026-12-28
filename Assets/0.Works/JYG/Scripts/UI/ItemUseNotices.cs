using System.Collections.Generic;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>
    /// 즉시 쓰는 아이템을 쓰면 무엇을 썼는지 알린다. 아이템마다 한 줄씩 아래로 늘어놓고,
    /// 다 나간 줄이 자리를 비운 뒤에 아래의 줄을 올려 서로 겹치지 않게 한다.
    /// </summary>
    public class ItemUseNotices : MonoBehaviour
    {
        [SerializeField] private ItemUser user;
        [SerializeField] private ItemUseNotice noticePrefab;
        [Tooltip("알림 한 줄의 높이")]
        [SerializeField, Min(0f)] private float rowHeight = 108f;

        private readonly List<ItemUseNotice> _notices = new();

        private void OnEnable()
        {
            user.Used += ShowUse;
        }

        private void OnDisable()
        {
            user.Used -= ShowUse;
        }

        private void ShowUse(InstantItemDataSO item)
        {
            ItemUseNotice notice = _notices.Find(other => other.Item == item);
            if (notice != null)
            {
                notice.AddUse();
                return;
            }

            notice = Instantiate(noticePrefab, transform);
            notice.Closed += Remove;
            notice.Open(item, GetTop(_notices.Count));
            _notices.Add(notice);
        }

        private void Remove(ItemUseNotice notice)
        {
            _notices.Remove(notice);
            Destroy(notice.gameObject);
            for (int i = 0; i < _notices.Count; i++) _notices[i].MoveTo(GetTop(i));
        }

        private float GetTop(int row) => -row * rowHeight;
    }
}
