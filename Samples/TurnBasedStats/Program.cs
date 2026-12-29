// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Globalization;
using System.Linq;
using GFramework.Game.Abstractions.Config;
using GFramework.Game.Config;
using GFramework.Game.Yaml.Config;
using GFramework.Game.Config.Generated;
using GFramework.Gameplay.Stats;

var root = args.Length == 0 ? AppContext.BaseDirectory : args[0];
var registry = new ConfigRegistry();
var loader = new YamlConfigLoader(root).RegisterAllGeneratedConfigTables();
try
{
    await loader.LoadAsync(registry).ConfigureAwait(false);
}
catch (ConfigLoadException error)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

var potions = registry.GetTable<string, PotionConfig>("potion").All()
    .Select(static potion => (AttackMultiplier: (float)potion.AttackMultiplier, potion.Rounds))
    .ToArray();

const float baseAttack = 10f;
const float equipmentBonus = 4f;
Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Equipment only: {Attack(1f):0.##}"));
var lastRound = potions.Length == 0 ? 1 : potions.Max(static potion => potion.Rounds) + 1;
var activeModifiers = new StatOperation[potions.Length];
for (var round = 1; round <= lastRound; round++)
{
    var active = 0;
    foreach (var (attackMultiplier, rounds) in potions)
    {
        if (round <= rounds)
            activeModifiers[active++] = new StatOperation(StatOperationKind.Maximum, attackMultiplier);
    }

    var strongest = StatEvaluator.Evaluate(1f, activeModifiers.AsSpan(0, active));
    // Potion eligibility belongs to this game's turn counter. The two modifier groups compose in order.
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Round {round}: {Attack(strongest):0.##}"));
}

return 0;

static float Attack(float potionMultiplier) => StatEvaluator.Evaluate(baseAttack,
[
    new(StatOperationKind.Add, equipmentBonus),
    new(StatOperationKind.Multiply, potionMultiplier),
]);
