using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MFPS.Addon.PlayerSelector
{
    public class bl_PSTeamUI : MonoBehaviour
    {
        public TextMeshProUGUI TeamNameText;
        public TextMeshProUGUI OperatorNameText;
        public Image PreviewImage;
        public GameObject FavUI;
        public GameObject FavButton;
        private Team UITeam = Team.All;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="info"></param>
        /// <param name="team"></param>
        public void SetUp(bl_PlayerSelectorInfo info, Team team)
        {
            UITeam = team;
            TeamNameText.text = team.GetTeamName().ToUpper();
            OperatorNameText.text = info.Name.ToUpper();
            PreviewImage.sprite = info.Icon;
            bool fav = (team == bl_PlayerSelectorData.GetFavoriteTeam());

            FavButton.SetActive(!fav);
            FavUI.SetActive(fav);
            bl_PlayerSelector.onPlayerListedInTeam?.Invoke(info, team);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="team"></param>
        public void SetTeamFav(Team team)
        {
            bool fav = (team == UITeam);

            FavButton.SetActive(!fav);
            FavUI.SetActive(fav);
        }
    }
}