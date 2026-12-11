using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public abstract class CardviewBase : MonoBehaviour
{
    [Header("UI")]
    public Image artworkImage;
    public TMP_Text nameText;
    public TMP_Text descriptionText;
    public TMP_Text costText;
    public TMP_Text attackText;
    public TMP_Text healthText;
    public Image raceImage;
    public TMP_Text typeText;

    // Orb and shield behind attack and health, matching the minion; hidden for spells and artifacts.
    public GameObject attackBadge;
    public GameObject healthBadge;

    public RuntimeCard runtimeCard;
    private HandManager handManager;

    public void SetCard(RuntimeCard card)
    {
        if (GetComponent<CardHoverZoom>() == null)
            gameObject.AddComponent<CardHoverZoom>();
        runtimeCard = card;
        // get runtime card. Get data from it.
        CardData data = card.Data;

        LocalizationManager localization = LocalizationManager.Instance;
        nameText.text = localization == null ? data.cardName : localization.GetCardName(data);
        descriptionText.text =
            localization == null ? data.description : localization.GetCardText(data);
        costText.text = data.manaCost.ToString();

        if (artworkImage != null)
        {
            artworkImage.sprite = data.DisplayArtwork;
        }

        attackText.gameObject.SetActive(false);
        healthText.gameObject.SetActive(false);
        raceImage.gameObject.SetActive(false);
        SetBadgesVisible(false);

        // The yellow tag shows the race (units) or the card type.
        typeText.gameObject.SetActive(true);
        typeText.text = CardTypeLabel.For(data);

        if (data is MonsterData unit)
        {
            attackText.gameObject.SetActive(true);
            healthText.gameObject.SetActive(true);
            SetBadgesVisible(true);

            attackText.text = unit.attack.ToString();
            healthText.text = unit.health.ToString();
            if (unit.TypeIcon != null)
            {
                raceImage.gameObject.SetActive(true);
                raceImage.sprite = unit.TypeIcon;
            }
        }
    }

    private void SetBadgesVisible(bool visible)
    {
        if (attackBadge != null)
            attackBadge.SetActive(visible);

        if (healthBadge != null)
            healthBadge.SetActive(visible);
    }

    public void RefreshCardView()
    {
        if (runtimeCard == null)
            return;

        if (costText != null)
        {
            costText.text = runtimeCard.GetManaCost().ToString();
        }

        // Keep any other runtime-updating fields here later.
    }
}
