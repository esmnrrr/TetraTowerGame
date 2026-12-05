using System;
using UnityEngine;
using UnityEngine.UI;
using Game.Domain.Boards;

namespace Game.Presentation.Lobby
{
    /// Host sekmesindeki platform ikonları: açık olan seçilebilir, kilitli olanlar tıklanmaz.
    public class BoardSelectorView : MonoBehaviour
    {
        [Serializable]
        private class Slot
        {
            public Button button;
            public Image icon;
            public GameObject lockIcon;
            public GameObject selectedMark;
        }

        [SerializeField] private BoardCatalog catalog;
        [SerializeField] private Slot[] slots;

        public int SelectedIndex { get; private set; }

        private void Awake()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                BoardDefinition def = i < catalog.Count ? catalog.Get(i) : null;
                bool usable = def != null && def.unlocked;

                if (def != null && def.icon != null) slots[i].icon.sprite = def.icon;
                slots[i].lockIcon.SetActive(!usable);
                slots[i].button.interactable = usable;
                slots[i].button.onClick.AddListener(() => Select(index));
            }
            Select(0);
        }

        private void Select(int index)
        {
            SelectedIndex = index;
            for (int i = 0; i < slots.Length; i++)
                slots[i].selectedMark.SetActive(i == index);
        }
    }
}