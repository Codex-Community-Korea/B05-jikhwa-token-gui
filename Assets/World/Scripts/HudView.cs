using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace FastForwardHero.World
{
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] private Text ageValue;
        [SerializeField] private Text attackValue;
        [SerializeField] private Text speedValue;
        [SerializeField] private Text slowValue;

        public void Render(int age, int attack, int speedPercent, float slowSeconds)
        {
            ageValue.text = age.ToString();
            attackValue.text = attack.ToString();
            speedValue.text = speedPercent + "%";
            slowValue.text = slowSeconds.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
