using System;
using Bingo.App.Views;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>One power-up on the loadout screen: icon, name, owned charges, a tip star, and whether it is equipped.</summary>
    public sealed class LoadoutTileView : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image card;
        [SerializeField] Image face;
        [SerializeField] Image icon;
        [SerializeField] TMP_Text iconLabel;
        [SerializeField] TMP_Text nameLabel;
        [SerializeField] TMP_Text ownedLabel;
        [SerializeField] GameObject tipBadge;
        [SerializeField] GameObject equippedBadge;
        [SerializeField] GameObject addBadge;
        [SerializeField] GameObject emptyOverlay;

        // Equipped power-ups sit on a deep green card with a golden tag; the ones still on offer are light and bright.
        static readonly Color CardEquipped = new Color(0.05f, 0.30f, 0.18f, 0.92f);
        static readonly Color CardIdle = new Color(0.62f, 0.88f, 0.28f, 1f);
        static readonly Color TextOnDark = Color.white;
        static readonly Color TextOnLight = new Color(0.07f, 0.30f, 0.17f);

        public event Action<Bingo.Core.PowerUpId> Clicked;

        Bingo.Core.PowerUpId _id;

        void Awake() => button.onClick.AddListener(() => Clicked?.Invoke(_id));

        public void Bind(LoadoutTileInfo info, PowerUpSkinSet.Entry skin)
        {
            _id = info.Id;
            nameLabel.text = info.Name;
            ownedLabel.text = info.Owned.ToString();

            if (skin.face != null) face.sprite = skin.face;
            icon.sprite = skin.icon;
            icon.gameObject.SetActive(skin.icon != null);
            iconLabel.gameObject.SetActive(skin.icon == null);
            iconLabel.text = skin.label ?? "";

            card.color = info.Equipped ? CardEquipped : CardIdle;
            nameLabel.color = info.Equipped ? TextOnDark : TextOnLight;
            equippedBadge.SetActive(info.Equipped);
            if (addBadge != null) addBadge.SetActive(!info.Equipped && info.Owned > 0);
            tipBadge.SetActive(info.Recommended && !info.Equipped);
            emptyOverlay.SetActive(info.Owned <= 0 && !info.Equipped);
        }
    }
}
