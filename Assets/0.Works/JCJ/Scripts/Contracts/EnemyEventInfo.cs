using UnityEngine;

namespace JCJ
{
    public readonly struct EnemyKilledInfo
    {
        /// <summary>정예 보정까지 더한 골드.</summary>
        public readonly int Gold;
        public readonly Vector3 Position;
        public readonly Vector3 HeadPosition;
        public readonly EnemyData Data;
        public readonly bool IsElite;

        public EnemyKilledInfo(int gold, Vector3 position, Vector3 headPosition, EnemyData data, bool isElite)
        {
            Gold = gold;
            Position = position;
            HeadPosition = headPosition;
            Data = data;
            IsElite = isElite;
        }
    }

    public readonly struct LastWordsInfo
    {
        public readonly EnemyData Data;
        /// <summary>EnemyData.LastWords에서 몇 번째 말인지.</summary>
        public readonly int Line;
        public readonly Vector3 Position;

        public LastWordsInfo(EnemyData data, int line, Vector3 position)
        {
            Data = data;
            Line = line;
            Position = position;
        }
    }

    public readonly struct EnemySpawnedInfo
    {
        public readonly Enemy Enemy;
        public readonly Vector3 Position;

        public EnemySpawnedInfo(Enemy enemy, Vector3 position)
        {
            Enemy = enemy;
            Position = position;
        }
    }

    public readonly struct BodyHitInfo
    {
        public readonly Enemy Enemy;
        /// <summary>실제로 들어간 피해량. 쉴드가 받았으면 쉴드에 들어간 값.</summary>
        public readonly float Damage;
        public readonly Vector3 Position;
        /// <summary>쉴드 피가 피해를 받았는지.</summary>
        public readonly bool Blocked;
        /// <summary>이번 공격으로 적이 죽었는지.</summary>
        public readonly bool Killed;
        /// <summary>이번 공격으로 쉴드가 다 깨졌는지.</summary>
        public readonly bool ShieldBroken;

        public BodyHitInfo(Enemy enemy, float damage, Vector3 position, bool blocked, bool killed,
            bool shieldBroken = false)
        {
            Enemy = enemy;
            Damage = damage;
            Position = position;
            Blocked = blocked;
            Killed = killed;
            ShieldBroken = shieldBroken;
        }
    }

    public readonly struct WeakPointHitInfo
    {
        public readonly Enemy Enemy;
        public readonly EnemyWeakPoint WeakPoint;
        /// <summary>약점 배율이 적용된 피해량.</summary>
        public readonly float Damage;
        public readonly Vector3 Position;
        /// <summary>이번 공격으로 약점이 파괴됐는지.</summary>
        public readonly bool Broke;
        /// <summary>이번 공격으로 적이 죽었는지.</summary>
        public readonly bool Killed;

        public WeakPointHitInfo(Enemy enemy, EnemyWeakPoint weakPoint, float damage, Vector3 position, bool broke,
            bool killed)
        {
            Enemy = enemy;
            WeakPoint = weakPoint;
            Damage = damage;
            Position = position;
            Broke = broke;
            Killed = killed;
        }
    }

    public readonly struct ProjectileFiredInfo
    {
        public readonly EnemyProjectile Projectile;

        public ProjectileFiredInfo(EnemyProjectile projectile) => Projectile = projectile;
    }

    public readonly struct ProjectileShotDownInfo
    {
        public readonly Vector3 Position;
        /// <summary>투사체의 크기. 보통 1이고 보스의 대형 투사체는 더 크다.</summary>
        public readonly float Size;

        public ProjectileShotDownInfo(Vector3 position, float size)
        {
            Position = position;
            Size = size;
        }
    }

    public enum AttackKind { Swing, Slam, Shout, Blaster, BossShout }

    public readonly struct EnemyAttackInfo
    {
        public readonly Enemy Enemy;
        public readonly AttackKind Kind;
        public readonly Vector3 Position;

        public EnemyAttackInfo(Enemy enemy, AttackKind kind, Vector3 position)
        {
            Enemy = enemy;
            Kind = kind;
            Position = position;
        }
    }

    public enum GroundShakeKind
    {
        /// <summary>보스의 발걸음.</summary>
        Step,
        /// <summary>착지하거나 쓰러져 땅에 부딪힘. 먼지가 인다.</summary>
        Impact,
        /// <summary>보스의 큰 공격이 플레이어에게 닿음.</summary>
        Blast,
        /// <summary>약점이 모두 부서진 보스가 그로기에 빠짐. 화면만 흔들린다.</summary>
        Stagger,
    }

    public readonly struct GroundShakeInfo
    {
        public readonly GroundShakeKind Kind;
        public readonly Vector3 Position;
        /// <summary>0~1. 보스 착지가 1, 발걸음은 그보다 약하다.</summary>
        public readonly float Strength;

        public GroundShakeInfo(GroundShakeKind kind, Vector3 position, float strength)
        {
            Kind = kind;
            Position = position;
            Strength = strength;
        }
    }

    public enum BossMoment
    {
        /// <summary>몇 초 뒤 하늘에서 떨어진다. 경고 문구와 사이렌, 바닥 그림자에 쓴다.</summary>
        Incoming,
        /// <summary>체력이 절반 아래로 내려가 빨라졌다.</summary>
        Enraged,
        /// <summary>큰 공격을 모으기 시작했다. 약점이 열린다.</summary>
        ChargeStarted,
        /// <summary>약점이 모두 부서져 공격이 취소되고 기절했다.</summary>
        ChargeStopped,
    }

    public readonly struct BossMomentInfo
    {
        public readonly BossMoment Moment;
        public readonly Vector3 Position;
        public readonly EnemyData Data;

        public BossMomentInfo(BossMoment moment, Vector3 position, EnemyData data)
        {
            Moment = moment;
            Position = position;
            Data = data;
        }
    }
}
