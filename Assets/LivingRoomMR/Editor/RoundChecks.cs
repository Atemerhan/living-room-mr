using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Assertions;

namespace LivingRoomMR
{
    public static class RoundChecks
    {
        [MenuItem("Living Room MR/Run Round Restart Checks")]
        public static void Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter desktop demo Play Mode first");
            var demo = UnityEngine.Object.FindObjectOfType<DesktopBuildDemo>();
            if (demo == null) throw new InvalidOperationException("Open the desktop demo first");
            demo.StartCoroutine(Check(demo.GetComponent<DesktopRound>()));
        }

        private static IEnumerator Check(DesktopRound round)
        {
            round.ResetRound();
            Assert.IsTrue(round.TryStartWaves());
            Assert.IsFalse(round.TryStartWaves());
            var enemy = round.GetComponentInChildren<EnemyWalker>();
            Assert.IsNotNull(enemy);
            Transform oldActors = enemy.transform.parent;
            var bolt = new GameObject("Check in-flight bolt").AddComponent<VirtualBolt>();
            bolt.transform.SetParent(oldActors);
            bolt.Launch(Vector3.right, 1f, 0);
            round.ResetRound();
            Assert.IsFalse(oldActors.gameObject.activeSelf);
            Assert.IsTrue(round.Preparing);
            yield return null;
            Assert.IsTrue(enemy == null && bolt == null && oldActors == null);
            yield return new WaitForSeconds(1.1f);
            Assert.IsNull(round.GetComponentInChildren<EnemyWalker>());
            Assert.IsTrue(round.TryStartWaves());
            Assert.IsNotNull(round.GetComponentInChildren<EnemyWalker>());
            round.ResetRound();
            Debug.Log("Round restart and duplicate-start checks passed");
        }
    }
}
