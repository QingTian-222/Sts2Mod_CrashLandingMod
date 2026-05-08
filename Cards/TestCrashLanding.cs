using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;  // 添加日志支持
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.ValueProps;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CrashLandingMod.Scripts.Cards;

[Pool(typeof(RegentCardPool))]
public class TestCrashLanding : CustomCardModel
{
	private const int energyCost = 1;
	private const CardType type = CardType.Attack;
	private const CardRarity rarity = CardRarity.Rare;
	private const TargetType targetType = TargetType.AllEnemies;
	private const bool shouldShowInCardLibrary = true;

	private static IReadOnlyList<CardModel> _allCardPrototypes;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(21, ValueProp.Move)];
	public override string PortraitPath => $"res://CrashLandingMod/images/cards/{nameof(TestCrashLanding)}.png";

	public TestCrashLanding() : base(energyCost, type, rarity, targetType, shouldShowInCardLibrary)
	{
	}

    private static readonly List<Type> _damageEnchantments = new List<Type>
        {
            typeof(Sharp),        // 锋利：伤害值增加 N 点
            typeof(Momentum),     // 动量：每次打出增加伤害 N 点
            typeof(Vigorous),     // 活力：第一次打出时造成 N 点额外伤害
            typeof(Corrupted),     // 腐化：伤害增加50%，但失去2生命
            typeof(Inky),             // 墨汁：来自墨汁之刃的附魔
            typeof(Instinct),         // 本能：伤害翻倍
        };

    private static readonly List<Type> _blockEnchantments = new List<Type>
        {
            typeof(Nimble),        // 灵巧：格挡值增加 N 点
        };

    private static readonly List<Type> _generalEnchantments = new List<Type>
        {
            typeof(Adroit),       // 伶俐：获得3点格挡（固定值）    
            typeof(Clone),            // 克隆：可在休息处复制
            typeof(Glam),             // 华彩：每场战斗可重放一次
            typeof(PerfectFit),       // 完美契合：洗入时放在抽牌堆顶
            typeof(Sown),             // 播种：第一次打出时获得1能量
            typeof(Steady),           // 稳定：获得保留
            typeof(Swift),            // 迅速：第一次打出时抽 N 张牌
            typeof(TezcatarasEmber)   // 特兹卡塔拉的余烬：费用为0且获得永恒
        };



    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		// 1. 造成伤害
		await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue)
			.FromCard(this)
			.TargetingAllOpponents(base.CombatState)
			.WithHitFx("vfx/vfx_heavy_blunt", null, "heavy_attack.mp3")
			.WithHitVfxSpawnedAtBase()
			.Execute(choiceContext);

		int num = 10 - CardPile.GetCards(base.Owner, PileType.Hand).Count();
		var allPrototypes = GetAllCardPrototypes();

		var rng = base.Owner.RunState.Rng.CombatCardGeneration;
		List<CardModel> cardsToAdd = new List<CardModel>(num);
        for (int i = 0; i < num; i++)
        {
            CardModel template = rng.NextItem(allPrototypes);
            CardModel newCard = base.CombatState.CreateCard(template, base.Owner);
            ApplyEnchant(newCard,rng);
            cardsToAdd.Add(newCard);
        }

        await CardPileCmd.AddGeneratedCardsToCombat(cardsToAdd, PileType.Hand, addedByPlayer: true);
    }

    private void ApplyEnchant(CardModel newCard, Rng rng)
    {
        if (rng.NextInt(1,8)==1 && newCard.Type != CardType.Status && newCard.Type != CardType.Curse)
        {
            List<Type> available = new List<Type>();
            if (newCard.Type == CardType.Attack)
                available.AddRange(_damageEnchantments);
            if (newCard.GainsBlock)
                available.AddRange(_blockEnchantments);
            available.AddRange(_generalEnchantments);
            if (ModelDb.Enchantment<SoulsPower>().CanEnchant(newCard))
                available.Add(typeof(SoulsPower));
            if (ModelDb.Enchantment<Slither>().CanEnchant(newCard))
                available.Add(typeof(Slither));
            Type enchantType = rng.NextItem(available);

            Log.Info($"为卡牌 {newCard.Title} 添加附魔：{enchantType.Name} " + "!!!");

            if (enchantType == typeof(Sharp))
                CardCmd.Enchant<Sharp>(newCard, 2);
            else if (enchantType == typeof(Momentum))
                CardCmd.Enchant<Momentum>(newCard, 5);
            else if (enchantType == typeof(Vigorous))
                CardCmd.Enchant<Vigorous>(newCard, 5);
            else if (enchantType == typeof(Corrupted))
                CardCmd.Enchant<Corrupted>(newCard, 2);
            else if (enchantType == typeof(Inky))
                CardCmd.Enchant<Inky>(newCard, 2);
            else if (enchantType == typeof(Instinct))
                CardCmd.Enchant<Instinct>(newCard, 1);
            else if (enchantType == typeof(Adroit))
                CardCmd.Enchant<Adroit>(newCard, 3);
            else if (enchantType == typeof(Nimble))
                CardCmd.Enchant<Nimble>(newCard, 2);
            else if (enchantType == typeof(Goopy))
                CardCmd.Enchant<Goopy>(newCard, 1);
            else if (enchantType == typeof(Clone))
                CardCmd.Enchant<Clone>(newCard, 1);
            else if (enchantType == typeof(Glam))
                CardCmd.Enchant<Glam>(newCard, 1);
            else if (enchantType == typeof(PerfectFit))
                CardCmd.Enchant<PerfectFit>(newCard, 1);
            else if (enchantType == typeof(Slither))
                CardCmd.Enchant<Slither>(newCard, 1);
            else if (enchantType == typeof(Sown))
                CardCmd.Enchant<Sown>(newCard, 1);
            else if (enchantType == typeof(Steady))
                CardCmd.Enchant<Steady>(newCard, 1);
            else if (enchantType == typeof(Swift))
                CardCmd.Enchant<Swift>(newCard, 1);
            else if (enchantType == typeof(TezcatarasEmber))
                CardCmd.Enchant<TezcatarasEmber>(newCard, 1);
            else if (enchantType == typeof(SoulsPower))
                CardCmd.Enchant<SoulsPower>(newCard, 1);
        }
    }


    protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(5);
	}

	private static IReadOnlyList<CardModel> GetAllCardPrototypes()
	{
		if (_allCardPrototypes != null)
			return _allCardPrototypes;
		var selectedPools = new CardPoolModel[]
		{
		    ModelDb.CardPool<IroncladCardPool>(),
		    ModelDb.CardPool<SilentCardPool>(),
		    ModelDb.CardPool<DefectCardPool>(),
		    ModelDb.CardPool<NecrobinderCardPool>(),
		    ModelDb.CardPool<RegentCardPool>(),
		    ModelDb.CardPool<ColorlessCardPool>(),
		    ModelDb.CardPool<StatusCardPool>(),
		    ModelDb.CardPool<CurseCardPool>(),
		    ModelDb.CardPool<EventCardPool>(),
		    ModelDb.CardPool<TokenCardPool>(),
		};
        var combined = new List<CardModel>();
        foreach (var pool in selectedPools)
        {
            if (pool?.AllCards != null)
            {
                combined.AddRange(pool.AllCards);
            }
        }
        combined.RemoveAll(card => card.GetType() == typeof(MadScience));
        _allCardPrototypes = combined;
		return _allCardPrototypes;
	}

}
