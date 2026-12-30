using UnityEngine;

namespace CatchAndDecorate
{
    [DisallowMultipleComponent]
    public sealed class EnemyManager : MonoBehaviour
    {
#if UNITY_EDITOR
        // The Inspector and arena shortcuts must always edit and spawn the same assets.
        public const string GermA = "Assets/Prefab/ForkGerms/ForkGerm_A_Lime.prefab";
        public const string GermB = "Assets/Prefab/ForkGerms/ForkGerm_B_Grape.prefab";
        public const string GermC = "Assets/Prefab/ForkGerms/ForkGerm_C_Mint.prefab";
        public const string Spinner = "Assets/Prefab/SporeSpinner/SporeSpinner.prefab";
#endif
    }
}
