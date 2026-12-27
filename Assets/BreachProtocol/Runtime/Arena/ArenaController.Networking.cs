using System.Collections.Generic;
using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.AI;

namespace BreachProtocol
{
    public sealed partial class ArenaController
    {
        public PlayerController EnsureLanProxy(int heroIndex, int slot)
        {
            if (_lanProxy)
                return _lanProxy;
            HeroSpec[] heroes = _game.Config.GetHeroSpecs();
            int index = Mathf.Clamp(heroIndex, 0, heroes.Length - 1);
            GameObject proxyObject = new GameObject("联机队友代理");
            proxyObject.transform.SetParent(transform, false);
            proxyObject.AddComponent<CharacterController>();
            PlayerController proxy = proxyObject.AddComponent<PlayerController>();
            proxy.InitializeProxy(this, heroes[index], LanClientSpawnPosition, slot, index);
            ApplyAmmoModeToWeapons(proxy.Weapons);
            _lanProxy = proxy;
            return proxy;
        }

        public void RemoveLanClientProxy()
        {
            if (_lanProxy)
            {
                RuntimeRegistry.Unregister(_lanProxy);
                Destroy(_lanProxy.gameObject);
            }
            _lanProxy = null;
            if (!_ended && IsLanHost && Player && !Player.IsAlive)
                EndRun(false);
        }

        private EnemyController SpawnRemoteEnemy(EnemySpec spec, int netId, Vector3 position)
        {
            GameObject enemyObject = new GameObject("远端敌人_" + spec.DisplayName);
            enemyObject.transform.SetParent(DynamicRoot, false);
            EnemyController controller = enemyObject.AddComponent<EnemyController>();
            controller.InitializeRemote(this, spec, netId, position);
            return controller;
        }

        public void NotifyLanFeedback(in LanFeedbackPacket packet)
        {
            if (!IsLanClient || !packet.Hit)
                return;
            NotifyHit(packet.Headshot, packet.Killed, packet.Damage);
            if (_game && _game.Audio)
                _game.Audio.Play(packet.Headshot ? Sfx.Headshot : Sfx.Hit, 0.8f, Random.Range(0.95f, 1.06f));
        }

        public void NotifyLanAbilityCast(byte slot, Vector3 dashDirection)
        {
            if (!IsLanClient || !Player || !Player.Abilities || Player.Abilities.QAbility == null)
                return;
            HeroSpec hero = Player.Hero;
            switch (slot)
            {
                case 0:
                    SpawnExplosionEffect(Player.transform.position, 1.4f, new Color(1f, 0.55f, 0.18f, 0.30f));
                    ShowToast("Q「" + hero.Q.DisplayName + "」已释放");
                    break;
                case 1:
                    if (hero.E.Kind == AbilityKind.TacticalDash && Player.IsAlive &&
                        dashDirection.sqrMagnitude > 0.001f)
                    {
                        Vector3 direction = new Vector3(dashDirection.x, 0f, dashDirection.z);
                        if (direction.sqrMagnitude < 0.001f)
                            direction = Player.transform.forward;
                        Player.BeginDash(direction, hero.E.Duration, hero.E.Amount);
                        SpawnExplosionEffect(Player.transform.position, 1.6f, new Color(1f, 0.35f, 0.12f, 0.45f));
                    }
                    else if (hero.E.Kind == AbilityKind.GroundSlam)
                    {
                        SpawnGroundSlamEffect(Player.transform.position, hero.E.Radius,
                            new Color(0.62f, 0.62f, 1f, 0.72f));
                    }
                    else
                    {
                        SpawnExplosionEffect(Player.transform.position, 1.8f, new Color(0.30f, 0.80f, 1f, 0.35f));
                    }
                    ShowToast("E「" + hero.E.DisplayName + "」已释放");
                    break;
                case 2:
                    SpawnExplosionEffect(Player.transform.position, 3f, _game.Config.GetAccentColor(Player.HeroIndex));
                    ShowToast("X「" + hero.X.DisplayName + "」启动");
                    break;
            }
            if (_game && _game.Audio)
                _game.Audio.Play(Sfx.Ability, 0.85f);
        }

        public void ApplyLanSnapshot(LanSnapshot snapshot)
        {
            if (!IsLanClient || !Player || !Player.Abilities || !Player.Weapons)
                return;
            Player.Abilities.ApplySnapshot(snapshot.Abilities);
            Player.Weapons.ApplyClientSnapshot(snapshot.Weapons);
            if (Player.Grenades)
                Player.Grenades.ApplyNetworkState(snapshot.Weapons.GrenadeCharges,
                    snapshot.Weapons.GrenadeRechargeRemaining);
            Player.ApplyNetworkStatuses(snapshot.Self.StatusFlags, snapshot.Self.KillPassiveRemaining,
                snapshot.Self.OverloadRemaining, snapshot.Self.HunterVisionRemaining,
                snapshot.Self.FortressFormRemaining, snapshot.Self.LifeOverloadRemaining);

            float previousTotal = Player.Health.Health + Player.Health.Shield +
                                  Player.Health.TemporaryShield + Player.Health.TemporaryHealth;
            Player.Health.RestoreSnapshot(snapshot.Self.MaxHealth, snapshot.Self.Health,
                snapshot.Self.MaxShield, snapshot.Self.Shield,
                snapshot.Self.TemporaryShield, snapshot.Self.TemporaryShieldRemaining,
                snapshot.Self.TemporaryHealth, snapshot.Self.TemporaryHealthRemaining);
            float currentTotal = Player.Health.Health + Player.Health.Shield +
                                 Player.Health.TemporaryShield + Player.Health.TemporaryHealth;
            if (_hasAppliedSnapshot && previousTotal - currentTotal > 0.01f)
                Player.NotifyNetworkDamage(previousTotal - currentTotal, snapshot.Self.DamageSource);
            _hasAppliedSnapshot = true;

            if (!snapshot.Self.Alive)
            {
                if (!_clientDeathShown)
                {
                    _clientDeathShown = true;
                    ShowToast("你已阵亡，等待队友完成本局…");
                }
                Player.MarkDeadFromNetwork();
            }

            Vector3 drift = snapshot.Self.Position - Player.transform.position;
            if (drift.sqrMagnitude > 16f)
                Player.SnapToNetworkPosition(snapshot.Self.Position);

            if (Wave != null)
                Wave.ApplySnapshot(snapshot.Wave);
            _game.Stats.RestoreSnapshot(snapshot.Stats);
            UpdateRemoteHostAvatar(in snapshot.HostPlayer);
            SyncRemoteEnemies(snapshot);
            SyncRemotePickups(snapshot);
        }

        public void ApplyNetworkResult(bool victory, in LanStatsSnapshot stats)
        {
            if (!IsLanClient || _ended)
                return;
            _game.Stats.RestoreSnapshot(in stats);
            _ended = true;
            _victory = victory;
            _paused = false;
            Wave?.Stop();
            CleanupCombatObjects();
            ResetPlayerState(Player);
            Time.timeScale = 0f;
            _game.Input.EnterMenuMode();
            if (_game.Audio)
                _game.Audio.Play(victory ? Sfx.Victory : Sfx.Defeat, 1f);
            if (_hud)
                _hud.ShowResult(victory);
        }

        private void UpdateRemoteHostAvatar(in LanPlayerSnapshot hostPlayer)
        {
            if (!_remoteHostAvatar)
            {
                Color accent = _game.Config.GetAccentColor(hostPlayer.HeroIndex);
                _remoteHostAvatar = RemoteAvatar.Build(transform, hostPlayer.HeroIndex, accent);
                _remoteHostAvatar.name = "远端主机玩家";
                _remoteHostAvatar.transform.position = hostPlayer.Position;
            }
            Vector3 target = hostPlayer.Position;
            if (!hostPlayer.Alive)
                target.y = Mathf.Min(target.y, 0.25f);
            Transform avatar = _remoteHostAvatar.transform;
            float distance = Vector3.Distance(avatar.position, target);
            avatar.position = distance > 4f ? target : Vector3.Lerp(avatar.position, target, 0.45f);
            avatar.rotation = Quaternion.Slerp(avatar.rotation, Quaternion.Euler(0f, hostPlayer.Yaw, 0f), 0.45f);
        }

        private void SyncRemoteEnemies(LanSnapshot snapshot)
        {
            int count = Mathf.Clamp(snapshot.EnemyCount, 0, snapshot.Enemies.Length);
            for (int i = 0; i < count; i++)
            {
                LanEnemySnapshot data = snapshot.Enemies[i];
                if (!_remoteEnemies.TryGetValue(data.NetId, out EnemyController enemy) || !enemy)
                {
                    EnemySpec spec = ResolveEnemySpec((EnemyKind)data.Kind);
                    enemy = SpawnRemoteEnemy(spec, data.NetId, data.Position);
                    _remoteEnemies[data.NetId] = enemy;
                }
                enemy.ApplyRemoteSnapshot(in data);
            }
            if (_remoteEnemies.Count <= count)
                return;
            _remoteRemoveBuffer.Clear();
            foreach (KeyValuePair<int, EnemyController> pair in _remoteEnemies)
            {
                bool present = false;
                for (int i = 0; i < count; i++)
                {
                    if (snapshot.Enemies[i].NetId == pair.Key)
                    {
                        present = true;
                        break;
                    }
                }
                if (!present)
                    _remoteRemoveBuffer.Add(pair.Key);
            }
            for (int i = 0; i < _remoteRemoveBuffer.Count; i++)
            {
                int id = _remoteRemoveBuffer[i];
                if (!_remoteEnemies.TryGetValue(id, out EnemyController removed))
                    continue;
                _remoteEnemies.Remove(id);
                if (removed)
                {
                    RuntimeRegistry.Unregister(removed);
                    Destroy(removed.gameObject);
                }
            }
        }

        private EnemySpec ResolveEnemySpec(EnemyKind kind)
        {
            if (_enemySpecs.TryGetValue(kind, out EnemySpec spec))
                return spec;
            return _enemySpecArray != null && _enemySpecArray.Length > 0 ? _enemySpecArray[0] : null;
        }

        private void SyncRemotePickups(LanSnapshot snapshot)
        {
            int count = Mathf.Clamp(snapshot.PickupCount, 0, snapshot.Pickups.Length);
            for (int i = 0; i < count; i++)
            {
                LanPickupSnapshot data = snapshot.Pickups[i];
                if (!_remotePickups.TryGetValue(data.NetId, out Pickup pickup) || !pickup)
                {
                    pickup = Pickup.Create(this, (PickupKind)data.Kind, data.Position);
                    pickup.NetId = data.NetId;
                    _remotePickups[data.NetId] = pickup;
                }
            }
            if (_remotePickups.Count <= count)
                return;
            _remoteRemoveBuffer.Clear();
            foreach (KeyValuePair<int, Pickup> pair in _remotePickups)
            {
                bool present = false;
                for (int i = 0; i < count; i++)
                {
                    if (snapshot.Pickups[i].NetId == pair.Key)
                    {
                        present = true;
                        break;
                    }
                }
                if (!present)
                    _remoteRemoveBuffer.Add(pair.Key);
            }
            for (int i = 0; i < _remoteRemoveBuffer.Count; i++)
            {
                int id = _remoteRemoveBuffer[i];
                if (!_remotePickups.TryGetValue(id, out Pickup removed))
                    continue;
                _remotePickups.Remove(id);
                if (removed)
                    Destroy(removed.gameObject);
            }
        }
    }
}
