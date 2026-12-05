#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Identifies which scene is currently open (0 = MainMenu, 1..5 = Chapters 1..5).
    /// Placed once inside each separate .unity scene file in Assets/Scenes/.
    /// </summary>
    public class SceneLevelMarker : MonoBehaviour
    {
        [Tooltip("0 = MainMenu, 1 = Back Alley, 2 = Underground Gym, 3 = Parking Garage, 4 = Nightclub VIP, 5 = Penthouse")]
        public int sceneLevelNumber = 0;
    }
}
