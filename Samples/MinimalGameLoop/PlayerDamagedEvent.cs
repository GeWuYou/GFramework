// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace MinimalGameLoop;

/// <summary>表示一次敌方攻击结算后发出的玩家受击或闪避事件。</summary>
/// <param name="Damage">实际生效的生命值扣减量；闪避成功时为 0。</param>
/// <param name="RemainingHp">结算后玩家剩余生命值。</param>
/// <param name="Dodged">指示本次攻击是否被输入缓冲窗口中的闪避动作化解。</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct PlayerDamagedEvent(int Damage, int RemainingHp, bool Dodged);
