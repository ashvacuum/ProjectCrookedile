using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Boss;
using Crookedile.Data.Campaign;
using Crookedile.Data.Enemy;
using Crookedile.Gameplay.Battle;
using Opsive.BehaviorDesigner.Runtime;
using Opsive.BehaviorDesigner.Runtime.Tasks.Composites;
using Opsive.BehaviorDesigner.Runtime.Tasks.Events;
using Opsive.GraphDesigner.Runtime;
using UnityEditor;
using UnityEngine;

namespace Crookedile.EditorTools
{
    public static class BossAuthoring
    {
        public const string EXAMPLE_FOLDER = "Assets/Data/Bosses/Debate Prototype";
        public const string EXAMPLE_ENCOUNTER = EXAMPLE_FOLDER + "/Debate Prototype.asset";

        public static void CreateExample()
        {
            if (AssetDatabase.LoadAssetAtPath<BattleEncounterData>(EXAMPLE_ENCOUNTER) != null)
            {
                EditorGUIUtility.PingObject(
                    AssetDatabase.LoadAssetAtPath<BattleEncounterData>(EXAMPLE_ENCOUNTER)
                );
                return;
            }

            Directory.CreateDirectory(EXAMPLE_FOLDER);
            AssetDatabase.Refresh();
            var rallyEffect = new RaiseTargetHostilityEffect();
            SetField(rallyEffect, "_target", TargetType.AllAllies);
            var swayEffect = new RaiseTargetHostilityEffect();
            SetField(swayEffect, "_target", TargetType.RandomReceptive);
            SetField(swayEffect, "_amount", 6);
            var wardEffect = new ApplyStatusBehaviorEffect();
            SetField(wardEffect, "_target", TargetType.RandomHostile);
            SetField(wardEffect, "_behavior", new WardedStatus());
            SetField(wardEffect, "_stacks", 1);
            SetField(wardEffect, "_duration", StatusDurationType.Permanent);
            var shieldEffect = new GainSupportEffect();
            SetField(shieldEffect, "_amount", 2);
            var pushEffect = new ApplyOpinionEffect();
            SetField(pushEffect, "_amount", 5);

            var rally = CreateMove(
                "Rally the Base",
                EnemyMoveType.RileOthers,
                rallyEffect
            );
            var sway = CreateMove(
                "Take Back the Microphone",
                EnemyMoveType.RileOthers,
                swayEffect
            );
            var ward = CreateMove(
                "Protect the Spokesperson",
                EnemyMoveType.Ward,
                wardEffect
            );
            var shield = CreateMove(
                "Stonewall",
                EnemyMoveType.DefendOpinion,
                shieldEffect
            );
            var push = CreateMove(
                "Closing Argument",
                EnemyMoveType.Attack,
                pushEffect
            );

            var boss = ScriptableObject.CreateInstance<BossData>();
            SetField(boss, "_displayName", "The Rival Candidate");
            SetField(
                boss,
                "_bundles",
                new List<BossMoveBundle>
                {
                    Bundle("Opening statements", 0, rally, push),
                    Bundle("Win them back", 1, sway, ward, push),
                    Bundle("Protect the lead", 1, shield, ward, push),
                }
            );
            AssetDatabase.CreateAsset(boss, EXAMPLE_FOLDER + "/Rival Candidate.asset");
            var graph = CreatePlanningTree();
            SetField(boss, "_behavior", graph);
            EditorUtility.SetDirty(boss);

            var audience = AssetDatabase
                .FindAssets("t:EnemyData")
                .Select(g =>
                    AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(g))
                )
                .Where(e => e != null && e.Moves.Count > 0)
                .OrderBy(e => e.name)
                .ToList();
            var preferred = audience
                .Where(e =>
                    e.name.Contains("Askal") || e.name.Contains("Maya") || e.name.Contains("Tanod")
                )
                .ToList();
            if (preferred.Count == 0)
                preferred = audience;
            if (preferred.Count == 0)
                throw new InvalidOperationException(
                    "Create audience enemy assets before the sample debate."
                );

            var session = ScriptableObject.CreateInstance<BattleSession>();
            var round = new BattleSession.BattleRound
            {
                label = "Debate stage",
                boss = boss,
                maxTurns = 8,
            };
            for (int i = 0; i < 4; i++)
                round.enemies.Add(preferred[i % preferred.Count]);
            session.rounds.Add(round);
            AssetDatabase.CreateAsset(session, EXAMPLE_FOLDER + "/Debate Session.asset");
            var encounter = ScriptableObject.CreateInstance<BattleEncounterData>();
            SetField(encounter, "_session", session);
            SetField(encounter, "_isBoss", true);
            SetField(encounter, "_displayName", "The Debate Stage");
            SetField(
                encounter,
                "_blurb",
                "A rival candidate contests your audience. Read their full plan before answering."
            );
            AssetDatabase.CreateAsset(encounter, EXAMPLE_ENCOUNTER);
            SetField(encounter, "_id", AssetDatabase.AssetPathToGUID(EXAMPLE_ENCOUNTER));
            EditorUtility.SetDirty(encounter);
            AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(encounter);
        }

        private static EnemyMoveData CreateMove(
            string name,
            EnemyMoveType type,
            BattleEffect effect
        )
        {
            var move = ScriptableObject.CreateInstance<EnemyMoveData>();
            SetField(move, "_moveName", name);
            SetField(move, "_moveType", type);
            SetField(move, "_effects", new List<BattleEffect> { effect });
            AssetDatabase.CreateAsset(move, EXAMPLE_FOLDER + "/" + name + ".asset");
            return move;
        }

        private static BossMoveBundle Bundle(
            string name,
            int cooldown,
            params EnemyMoveData[] moves
        )
        {
            var bundle = new BossMoveBundle();
            SetField(bundle, "_name", name);
            SetField(bundle, "_cooldownTurns", cooldown);
            SetField(bundle, "_moves", moves.ToList());
            return bundle;
        }

        private static Subtree CreatePlanningTree()
        {
            var graph =
                ScriptableObject.CreateInstance<Opsive.BehaviorDesigner.Runtime.Wrappers.Subtree>();
            ITreeLogicNode[] nodes =
            {
                new Selector(),
                new Sequence(),
                new CheckBossBoard { Metric = BossBoardMetric.OpinionPercent, Threshold = 75 },
                new ChooseBossBundle { BundleName = "Protect the lead" },
                new Sequence(),
                new CheckBossBoard { Metric = BossBoardMetric.ReceptiveAudience, Threshold = 2 },
                new ChooseBossBundle { BundleName = "Win them back" },
                new ChooseBossBundle { BundleName = "Opening statements" },
            };
            ushort[] parents = { ushort.MaxValue, 0, 1, 1, 0, 4, 4, 0 };
            ushort[] siblings =
            {
                ushort.MaxValue,
                4,
                3,
                ushort.MaxValue,
                7,
                6,
                ushort.MaxValue,
                ushort.MaxValue,
            };
            graph.LogicNodeProperties = new LogicNodeProperties[nodes.Length];
            for (ushort i = 0; i < nodes.Length; i++)
            {
                ((IRuntimeNode)nodes[i]).Index = i;
                nodes[i].ParentIndex = parents[i];
                nodes[i].SiblingIndex = siblings[i];
                graph.LogicNodeProperties[i] = new LogicNodeProperties(
                    Guid.NewGuid(),
                    new Vector2(
                        i == 0 ? 0 : (i < 4 ? -260 : 120),
                        i == 0 ? 0
                            : i == 1 || i == 4 || i == 7 ? 130
                            : 260
                    ),
                    220,
                    new LogicNodeProperties.NodeData
                    {
                        ParentIndex = parents[i],
                        SiblingIndex = siblings[i],
                        IsParent = nodes[i] is IParentNode,
                    },
                    "",
                    null
                );
            }
            graph.TreeLogicNodes = nodes;
            graph.EventNodes = new IEventNode[] { new Start { ConnectedIndex = 0 } };
            graph.EventNodeProperties = new[]
            {
                new NodeProperties(Guid.NewGuid(), new Vector2(0, -120)),
            };
            graph.Serialize();
            AssetDatabase.CreateAsset(graph, EXAMPLE_FOLDER + "/Rival Planning.asset");
            return graph;
        }

        public static void DuplicateBoss(BossData source)
        {
            string path = EditorUtility.SaveFilePanelInProject(
                "Independent boss variant",
                source.name + " Variant",
                "asset",
                "Choose a folder for this boss and its independent moves."
            );
            if (string.IsNullOrEmpty(path))
                return;

            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), path);
            var copy = AssetDatabase.LoadAssetAtPath<BossData>(path);
            var moves = new Dictionary<EnemyMoveData, EnemyMoveData>();
            foreach (var bundle in copy.Bundles)
            {
                var localMoves = new List<EnemyMoveData>();
                foreach (var move in bundle.Moves)
                {
                    if (!moves.TryGetValue(move, out var local))
                    {
                        string movePath = AssetDatabase.GenerateUniqueAssetPath(
                            Path.GetDirectoryName(path)
                                + "/"
                                + copy.name
                                + " "
                                + move.name
                                + ".asset"
                        );
                        AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(move), movePath);
                        local = AssetDatabase.LoadAssetAtPath<EnemyMoveData>(movePath);
                        moves.Add(move, local);
                    }
                    localMoves.Add(local);
                }
                SetField(bundle, "_moves", localMoves);
            }
            if (source.Behavior != null)
            {
                string treePath = AssetDatabase.GenerateUniqueAssetPath(
                    Path.GetDirectoryName(path) + "/" + copy.name + " Planning.asset"
                );
                AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source.Behavior), treePath);
                SetField(copy, "_behavior", AssetDatabase.LoadAssetAtPath<Subtree>(treePath));
            }
            EditorUtility.SetDirty(copy);
            AssetDatabase.SaveAssets();
            Selection.activeObject = copy;
        }

        private static void SetField(object owner, string name, object value)
        {
            for (var type = owner.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(
                    name,
                    System.Reflection.BindingFlags.Instance
                        | System.Reflection.BindingFlags.NonPublic
                );
                if (field == null)
                    continue;

                field.SetValue(owner, value);
                return;
            }
            throw new MissingFieldException(owner.GetType().Name, name);
        }
    }
}
