using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CatchAndDecorate.EditorTools
{
    // Keep the serialized names stable so prefab overrides and scene data survive label edits.
    public abstract class JapanesePlayerInspector : Editor
    {
        static readonly Dictionary<string, GUIContent> Labels = new()
        {
            ["gaugeScale"] = new("ゲージの大きさ", "HPと残機の表示倍率。1が標準です。"),
            ["gaugeMargin"] = new("左上からの位置", "Xは右方向、Yは下方向への余白です。基準解像度は960×540です。"),
            ["maxHP"] = new("最大HP", "開始・復帰時のHPです。次回の再生から反映します。"),
            ["attempts"] = new("初期残機", "最初の挑戦を含む回数です。次回の再生から反映します。"),
            ["immunitySeconds"] = new("無敵時間", "被弾後に追加のダメージを受けない時間（秒）。"),
            ["stunSeconds"] = new("操作停止時間", "被弾後に移動・視点・射撃・ジャンプを止める時間（秒）。"),
            ["knockbackDistance"] = new("押し戻す距離", "障害物がない場合に押し戻される距離（m）。"),
            ["pushSeconds"] = new("押し戻す時間", "ノックバックが止まるまでの時間（秒）。"),
            ["flashInterval"] = new("点滅間隔", "赤色と通常色が切り替わる間隔（秒）。"),
            ["testDamage"] = new("テストダメージ", "再生中にQキーを押すと受けるダメージです。"),
            ["m_Script"] = new("スクリプト", "このコンポーネントの処理を定義するファイルです。"),
            ["lens"] = new("カメラ", "視点と射撃の基準にするカメラです。"),
            ["robot"] = new("主人公モデル", "移動方向に合わせて回転するロボットです。"),
            ["moveSpeed"] = new("移動速度", "スティックを最大まで倒したときの移動速度（m/秒）。"),
            ["turnSpeed"] = new("方向転換速度", "移動方向へ主人公が振り向く速さ（度/秒）。"),
            ["stickSensitivity"] = new("スティック感度", "右スティックを最大まで倒したときの視点の回転速度（度/秒）。"),
            ["mouseSensitivity"] = new("マウス感度", "マウス入力1ピクセルあたりの視点の回転角度（度）。"),
            ["initialPitch"] = new("開始時の俯角", "開始時のカメラの角度（度）。正の値で見下ろし、負の値で見上げます。"),
            ["distance"] = new("カメラの距離", "注視点から後方への距離（m）。小さいほど主人公に近づきます。"),
            ["pivotHeight"] = new("注視点の高さ", "主人公の足元を基準にした注視点の高さ（m）。"),
            ["shoulderOffset"] = new("カメラの横位置", "右方向へのずらし幅（m）。0で中央、大きくすると主人公が画面の左に寄ります。"),
            ["jumpHeight"] = new("ジャンプの高さ", "地面からジャンプ頂点までの高さの目安（m）。"),
            ["gravityScale"] = new("重力倍率", "大きくするとジャンプの高さを保ちながら滞空時間が短くなります。"),
            ["animationView"] = new("モーション設定", "開くと待機、歩行、着地、射撃、タンクの動きを調整できます。"),
            ["idleRadius"] = new("待機の振れ幅", "四角い軌道の中心から各辺までの距離。0で胴体の移動を止めます。"),
            ["secondsPerSide"] = new("１辺の所要時間", "角で止まる時間を含めた１辺の秒数。４倍が１周の時間です。"),
            ["cornerPause"] = new("角で止まる割合", "１辺のうち静止する時間の割合。0.4なら40％です。"),
            ["cyclesPerSecond"] = new("歩行テンポ", "移動速度4m/秒での１秒あたりの歩行サイクル数。移動速度自体は変わりません。"),
            ["strideDegrees"] = new("手足の振り幅", "歩行時の脚の最大角度（度）。腕の振り幅も連動します。"),
            ["compression"] = new("体の沈み込み", "踏み切りと着地で胴体が下がる量です。"),
            ["recoil"] = new("射撃の反動", "発射直後に右腕が後ろに下がる量です。"),
            ["recovery"] = new("反動の戻り時間", "発射後に右腕が元の位置へ戻る時間（秒）。"),
            ["creamTilt"] = new("クリームの傾き", "タンク内のクリームの揺れの基準角度（度）。"),
            ["muzzle"] = new("発射口", "右腕のクリーム弾が出る位置です。"),
            ["shotPrefab"] = new("クリーム弾", "発射時に生成して再利用する弾のプレハブです。"),
            ["shotsPerSecond"] = new("秒間発射数", "射撃ボタンを押し続けたときの１秒あたりの発射数です。"),
            ["shotSpeed"] = new("弾速", "１秒間にクリーム弾が進む距離（m）。"),
            ["range"] = new("射程距離", "障害物に当たらなかった弾が消えるまでの飛距離（m）。"),
            ["shotRadius"] = new("弾の半径", "クリーム弾の見た目と当たり判定の半径（m）。"),
            ["view"] = new("視点", "旧一人称視点用のカメラです。"),
            ["stickDegreesPerSecond"] = new("スティック感度", "最大入力時の回転速度（度/秒）。"),
            ["mouseDegreesPerPixel"] = new("マウス感度", "１ピクセルあたりの回転角度（度）。"),
            ["pitchLimit"] = new("上下の角度制限", "上下に視点を動かせる最大角度（度）。"),
            ["catchFov"] = new("捕獲時の視野角", "捕獲時のズームの基準角度（度）。"),
            ["zoomSeconds"] = new("ズーム時間", "捕獲時に視点を切り替える時間（秒）。")
        };

        internal static GUIContent Label(string key) => Labels.TryGetValue(key, out var text) ? text : null;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var field = serializedObject.GetIterator();
            bool descend = true;
            while (field.NextVisible(descend))
            {
                bool group = field.propertyPath == "animationView";
                using (new EditorGUI.IndentLevelScope(field.depth))
                using (new EditorGUI.DisabledScope(field.name == "m_Script"))
                {
                    var label = Label(field.name);
                    if (label == null) EditorGUILayout.PropertyField(field, true);
                    else EditorGUILayout.PropertyField(field, label, !group);
                }
                descend = group && field.isExpanded;
            }
            serializedObject.ApplyModifiedProperties();
        }
    }

    [CustomEditor(typeof(PlayerHealthController)), CanEditMultipleObjects]
    public sealed class HealthInspector : JapanesePlayerInspector { }

    [CustomEditor(typeof(ThirdPersonController)), CanEditMultipleObjects]
    public sealed class ThirdPersonInspector : JapanesePlayerInspector { }

    [CustomEditor(typeof(CreamCannonController)), CanEditMultipleObjects]
    public sealed class CreamCannonInspector : JapanesePlayerInspector { }

    [CustomEditor(typeof(FirstPersonController)), CanEditMultipleObjects]
    public sealed class FirstPersonInspector : JapanesePlayerInspector { }
}
