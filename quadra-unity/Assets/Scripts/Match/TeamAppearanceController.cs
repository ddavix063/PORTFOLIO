using UnityEngine;

namespace Quadra
{
    /// <summary>Applies the selected team's palette to all visible player renderers.</summary>
    public class TeamAppearanceController : MonoBehaviour
    {
        [SerializeField] private TeamSide side = TeamSide.Home;
        [SerializeField] private TeamDefinition team;
        [SerializeField] private PlayerMotor[] players;
        [SerializeField] private Transform[] additionalVisualRoots;

        private MaterialPropertyBlock block;

        private void Awake()
        {
            TeamDefinition selected = MatchSetupSelection.GetTeam(side);
            if (selected) team = selected;
            ApplyAppearance();
        }

        public bool ApplyAppearance(TeamDefinition definition)
        {
            if (!definition) return false;
            team = definition;
            MatchSetupSelection.SetTeam(side, definition);
            return ApplyAppearance();
        }

        public bool ApplyAppearance()
        {
            if (!team || (players == null || players.Length == 0)
                && (additionalVisualRoots == null || additionalVisualRoots.Length == 0))
            {
                Debug.LogWarning("QUADRA: paleta visual sem equipe ou jogadores configurados.", this);
                return false;
            }

            if (block == null) block = new MaterialPropertyBlock();
            if (players != null)
            {
                foreach (PlayerMotor player in players)
                    if (player) ApplyPaletteToRoot(player.transform);
            }
            if (additionalVisualRoots != null)
            {
                foreach (Transform root in additionalVisualRoots)
                    if (root) ApplyPaletteToRoot(root);
            }
            return true;
        }

        private void ApplyPaletteToRoot(Transform root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer target in renderers)
            {
                Color color;
                if (target.name == "Jersey" || target.name.StartsWith("Jersey_Shoulder"))
                    color = team.PrimaryColor;
                else if (target.name.StartsWith("Jersey_") || target.name.StartsWith("Shorts_Trim")
                    || target.name.StartsWith("Socks_Trim") || target.name.StartsWith("Shoe_Sole"))
                    color = team.SecondaryColor;
                else if (target.name == "Shorts" || target.name.StartsWith("Leg_"))
                    color = team.SecondaryColor;
                else
                    continue;

                target.GetPropertyBlock(block);
                block.SetColor("_BaseColor", color);
                block.SetColor("_Color", color);
                target.SetPropertyBlock(block);
            }
        }
    }
}