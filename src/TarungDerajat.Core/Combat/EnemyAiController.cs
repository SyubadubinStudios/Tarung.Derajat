using TarungDerajat.Core.Data;

namespace TarungDerajat.Core.Combat;

/// <summary>
/// Controls enemy archetypes (Preman flanking, Pendekar adaptive parry, Siluman teleport, Multi-Phase Bosses)
/// and AI Partner support behavior when player 2 is AI-driven.
/// </summary>
public static class EnemyAiController
{
    public static CombatInput ComputePartnerAi(FighterEntity partner, CombatEngine engine, float dt)
    {
        CombatInput input = default;
        if (!partner.IsAlive) return input;

        var target = engine.FindNearestEnemy(partner.X, partner.Z);
        if (target == null)
        {
            // Follow P1 politely
            var p1 = engine.Player1;
            if (p1 != null)
            {
                float dx = (p1.X - 72f) - partner.X;
                float dz = (p1.Z + 14f) - partner.Z;
                if (MathF.Abs(dx) > 22f) input.MoveX = MathF.Sign(dx);
                if (MathF.Abs(dz) > 10f) input.MoveZ = MathF.Sign(dz);
            }
            return input;
        }

        float distX = target.X - partner.X;
        float distZ = target.Z - partner.Z;
        float absX = MathF.Abs(distX);
        float absZ = MathF.Abs(distZ);

        // Engage from flanking side
        float preferredDist = partner.HeroId == HeroId.Ujang ? 115f : 62f;
        if (absX > preferredDist) input.MoveX = MathF.Sign(distX);
        if (absZ > 16f) input.MoveZ = MathF.Sign(distZ);

        partner.AiAttackCooldown -= dt;
        partner.AiSpecialCooldown -= dt;

        // If target is pacifiable Emak Rusun, partner calms instead of hitting!
        if (target.CanBePacified && absX < 92f && absZ < 28f && partner.AiAttackCooldown <= 0f)
        {
            input.PacifyPressed = true;
            partner.AiAttackCooldown = 1.0f;
            return input;
        }

        if (absX <= preferredDist + 24f && absZ <= 28f && partner.AiAttackCooldown <= 0f)
        {
            if (partner.Spirit >= 35f && partner.AiSpecialCooldown <= 0f && engine.ActiveEnemyCount >= 2)
            {
                input.SpecialPressed = true;
                partner.AiSpecialCooldown = 4.5f;
                partner.AiAttackCooldown = 0.75f;
            }
            else
            {
                if (partner.ComboStep >= 2)
                    input.HeavyPressed = true;
                else
                    input.LightPressed = true;
                partner.AiAttackCooldown = 0.32f;
            }
        }

        if (partner.Hp / partner.MaxHp < 0.25f && !partner.ModeNekatUsed)
            input.ModeNekatPressed = true;

        return input;
    }

    public static CombatInput ComputeEnemyAi(FighterEntity enemy, CombatEngine engine, int slotIndex, float dt)
    {
        CombatInput input = default;
        if (!enemy.IsAlive || enemy.StunTimer > 0f) return input;

        var target = engine.FindNearestPlayer(enemy.X, enemy.Z);
        if (target == null) return input;

        enemy.AiThinkTimer -= dt;
        enemy.AiAttackCooldown -= dt;
        enemy.AiSpecialCooldown -= dt;
        enemy.AiTeleportCooldown -= dt;

        float dx = target.X - enemy.X;
        float dz = target.Z - enemy.Z;
        float absX = MathF.Abs(dx);
        float absZ = MathF.Abs(dz);

        // Supernatural Siluman / Gaib Boss / Mahajago Phase 2-3 teleport behind player!
        bool canTeleport = enemy.EnemyType is EnemyArchetype.SilumanGaib or EnemyArchetype.GaibBoss
            || (enemy.EnemyType == EnemyArchetype.FinalBossMahajago && enemy.BossPhase is 2 or 3);
        if (canTeleport && enemy.AiTeleportCooldown <= 0f && absX > 150f && enemy.CanAct)
        {
            float behindSign = target.FacingRight ? -1f : 1f;
            enemy.X = Math.Clamp(target.X + behindSign * 72f, engine.CameraMinX + 40f, engine.CameraMaxX - 40f);
            enemy.Z = target.Z;
            enemy.FacingRight = target.X >= enemy.X;
            enemy.AiTeleportCooldown = enemy.IsBoss ? 4.8f : 6.2f;
            engine.SpawnAfterimage(enemy, 0xFF2FB588);
            engine.SpawnBurst(enemy.X, enemy.Y + 46f, enemy.Z, 10, 0xFF2FB588, 0);
            engine.EmitSound(CombatSfxEvent.Teleport);
            return input;
        }

        // Pendekar & Boss adaptive block/parry if player is mid-attack nearby
        bool isSkilled = enemy.EnemyType is EnemyArchetype.Pendekar or EnemyArchetype.HumanBoss or EnemyArchetype.FinalBossMahajago;
        if (isSkilled && target.IsAttacking && absX < 105f && absZ < 32f)
        {
            if (enemy.RepeatedPlayerAttackCount >= 3 && enemy.AiSpecialCooldown <= 0f)
            {
                // Adaptive counter! Punishes spamming the same move 3x
                input.BlockJustPressed = true;
                input.BlockHeld = true;
                enemy.RepeatedPlayerAttackCount = 0;
                engine.SpawnPopup(enemy.X, enemy.Y + 115f, enemy.Z, "BACA GERAK!", 0xFFE8AA3D, 1.0f, true);
                return input;
            }
            if (enemy.AiThinkTimer < 0.15f)
            {
                input.BlockHeld = true;
                return input;
            }
        }

        // Flanking formation: odd enemies try to approach behind target, even in front
        float flankSide = (slotIndex % 2 == 0) ? 1f : -1f;
        float desiredX = target.X + flankSide * (enemy.IsBoss ? 78f : 66f);
        float desiredZ = target.Z + ((slotIndex % 3) - 1) * 14f;

        float toGoalX = desiredX - enemy.X;
        float toGoalZ = desiredZ - enemy.Z;

        if (MathF.Abs(toGoalX) > 16f) input.MoveX = MathF.Sign(toGoalX);
        if (MathF.Abs(toGoalZ) > 10f) input.MoveZ = MathF.Sign(toGoalZ);

        // Attack gating so crowds feel fair yet intense (max 2 aggressive attackers at once + bosses always active)
        float strikeRange = enemy.IsBoss ? 102f : 78f;
        bool inRange = absX <= strikeRange && absZ <= 28f;

        if (inRange && enemy.AiAttackCooldown <= 0f)
        {
            enemy.FacingRight = dx >= 0f;

            // Boss special / multi-phase wave attack
            if (enemy.IsBoss && enemy.AiSpecialCooldown <= 0f)
            {
                // In Phase 4 of Sang Mahajago ("Duel Murni tanpa kekuatan gaib"), only pure martial arts!
                if (enemy.EnemyType == EnemyArchetype.FinalBossMahajago && enemy.BossPhase == 4)
                {
                    input.HeavyPressed = true;
                    enemy.AiSpecialCooldown = 2.4f;
                }
                else
                {
                    input.SpecialPressed = true;
                    enemy.AiSpecialCooldown = enemy.BossPhase >= 2 ? 3.4f : 4.8f;
                }
                enemy.AiAttackCooldown = 0.85f;
                return input;
            }

            if (enemy.EnemyType == EnemyArchetype.EmakRusun)
            {
                input.LightPressed = true;
                enemy.AiAttackCooldown = 0.65f;
            }
            else if (enemy.EnemyType == EnemyArchetype.Pendekar)
            {
                if (enemy.ComboStep == 1) input.HeavyPressed = true;
                else input.LightPressed = true;
                enemy.AiAttackCooldown = 0.72f;
            }
            else
            {
                input.LightPressed = true;
                enemy.AiAttackCooldown = enemy.IsBoss ? 0.65f : 1.05f;
            }
        }
        else if (enemy.IsBoss && absX > 170f && absZ < 38f && enemy.AiSpecialCooldown <= 0f
                 && !(enemy.EnemyType == EnemyArchetype.FinalBossMahajago && enemy.BossPhase == 4))
        {
            // Ranged energy wave for bosses
            enemy.FacingRight = dx >= 0f;
            input.SpecialPressed = true;
            enemy.AiSpecialCooldown = 4.6f;
            enemy.AiAttackCooldown = 1.0f;
        }

        if (enemy.AiThinkTimer <= 0f)
            enemy.AiThinkTimer = 0.55f + (slotIndex % 4) * 0.14f;

        return input;
    }
}
