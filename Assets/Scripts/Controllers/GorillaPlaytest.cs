#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEditor;
using static CatchAndDecorate.EnemyManager;

namespace CatchAndDecorate
{
    // Arena playtest entry point, never included in a player build or saved in a scene.
    public sealed class GorillaPlaytest : MonoBehaviour
    {
        const string Giant = "Assets/Prefab/BlueMoldGorilla/BlueMoldGorilla.prefab";
        ThirdPersonController player;
        PlayerHealthController health;
        GameObject enemy;
        string selected;
        public GameObject CurrentEnemy(string path) => selected == path ? enemy : null;
        Pose lobby, entry;
        float radius;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (SceneManager.GetActiveScene().name != "SweetsKingdom") return;
            var arena = GameObject.Find("CrownArena");
            var player = FindAnyObjectByType<ThirdPersonController>();
            if (!arena || !player || arena.GetComponent<GorillaPlaytest>()) return;
            var trial = arena.AddComponent<GorillaPlaytest>();
            trial.player = player;
            trial.health = player.GetComponent<PlayerHealthController>();
            trial.lobby = new Pose(player.transform.position, player.transform.rotation);
            trial.entry = new Pose(arena.transform.position + new Vector3(0, .06f, -10), Quaternion.identity);
            if (trial.health) trial.health.Resumed += trial.OnResume;
        }

        void Update()
        {
            if (!player || !Application.isFocused || (health && health.Locked)) return;
            var keys = Keyboard.current;
            string choice = null;
            if (keys != null)
            {
                if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame) choice = GermA;
                else if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) choice = GermB;
                else if (keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame) choice = GermC;
                else if (keys.digit4Key.wasPressedThisFrame || keys.numpad4Key.wasPressedThisFrame) choice = Spinner;
            }
            if (choice == null)
            {
                bool mini = keys?.gKey.wasPressedThisFrame == true ||
                    Gamepad.current?.dpad.up.wasPressedThisFrame == true;
                if (!mini && keys?.hKey.wasPressedThisFrame != true &&
                    Gamepad.current?.dpad.down.wasPressedThisFrame != true) return;
                // Preserve the original arena exit shortcuts.
                choice = selected ?? (mini ? Spinner : Giant);
            }
            if (choice == selected) Leave();
            else Enter(choice);
        }

        void Enter(string choice)
        {
            var wall = GetComponentInChildren<MeshCollider>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(choice);
            var ray = new Ray(transform.position + Vector3.up * .5f, Vector3.forward);
            if (!prefab || !wall || !wall.Raycast(ray, out var hit, 50))
            {
                Debug.LogError("敵のPrefabまたは闘技場の外壁を確認できません。", this);
                return;
            }
            ClearEnemy();
            radius = hit.distance;
            selected = choice;
            player.Respawn(entry);
            if (health) health.SetCheckpoint(entry);
            Spawn(prefab);
        }

        void Spawn(GameObject prefab)
        {
            // Spawn inside the germ's 16 m detection range.
            float offset = prefab.GetComponent<ForkGermController>() ? 2f : 7f;
            enemy = Instantiate(prefab, transform.position + Vector3.forward * offset, Quaternion.Euler(0, 180, 0));
            if (enemy.TryGetComponent(out SporeSpinnerController spinner))
                spinner.Begin(player.transform, transform.position, radius);
            else if (enemy.TryGetComponent(out GorillaArenaController giant))
                giant.Begin(player.transform, transform.position, radius);
        }

        void ClearEnemy()
        {
            if (!enemy) return;
            enemy.SetActive(false);
            Destroy(enemy);
            enemy = null;
        }

        void OnResume(bool restart)
        {
            if (selected == null) return;
            if (restart) { Leave(); return; }
            ClearEnemy();
            Spawn(AssetDatabase.LoadAssetAtPath<GameObject>(selected));
        }

        void Leave()
        {
            selected = null;
            ClearEnemy();
            player.Respawn(lobby);
            if (health) health.SetCheckpoint(lobby);
        }
        void OnDestroy()
        {
            if (health) health.Resumed -= OnResume;
        }
    }
}
#endif
