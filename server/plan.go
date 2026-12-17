package main

import (
	"fmt"
	"sort"
	"strings"
)

type Pick struct {
	Index      int
	Label, Why string
	Cost       *int
	Score      int
}
type Route struct {
	Name, Race, Goal string
	Count            int
}
type Advice struct {
	Title, Reason, Economy, Position, Risk, Answer string
	Picks, Choices                                 []Pick
	Routes                                         []Route
	Notes                                          []string
}

var tribe = map[string][2]string{
	"BEAST":      {"野兽", "优先找能借召唤或亡语触发的成长牌，给衍生物留出位置。"},
	"PIRATE":     {"海盗", "围绕获取金币、购买或出牌的效果循环，留一个位置轮换经济随从。"},
	"DRAGON":     {"龙", "找能保留战斗增益或提供圣盾的随从，先让前排跨过攻击力门槛。"},
	"DEMON":      {"恶魔", "观察吞噬和酒馆加成能否配合。血量低时优先避开自伤。"},
	"MURLOC":     {"鱼人", "看手牌成长与战吼能否联动，给生成和发现留出手牌位。"},
	"ELEMENTAL":  {"元素", "找能随使用次数成长的随从。先打出成长核心，再轮换低费牌。"},
	"MECHANICAL": {"机械", "优先把磁力和增益交给能反复获得圣盾的机械。"},
	"NAGA":       {"纳迦", "先找能保留塑造法术效果的目标，再投入临时增益。"},
	"QUILBOAR":   {"野猪人", "对照宝石产量和单颗增益，优先补足较弱的一项。"},
	"UNDEAD":     {"亡灵", "重生与召唤需要场地。先让可替换的随从攻击，给后续召唤腾位。"},
}

func races(c Card) []string {
	var a []string
	for _, v := range strings.Split(c.Race, "/") {
		if _, ok := tribe[v]; ok {
			a = append(a, v)
		}
	}
	return a
}
func has(c Card, keywords ...string) bool {
	for _, k := range keywords {
		if strings.Contains(c.Text, k) {
			return true
		}
	}
	return false
}
func nval(a *int) int {
	if a == nil {
		return 0
	}
	return *a
}
func shield(c Card) bool { return c.Shield }
func shieldCount(a []Card) int {
	n := 0
	for _, v := range a {
		if shield(v) {
			n++
		}
	}
	return n
}
func routes(t Turn) []Route {
	board, shop := map[string]int{}, map[string]int{}
	for i, a := range [][]Card{t.Board, t.Hand, t.Shop} {
		for _, c := range a {
			if c.Type != "MINION" {
				continue
			}
			for _, r := range races(c) {
				if i == 2 {
					shop[r]++
				} else {
					board[r]++
				}
			}
		}
	}
	result := []Route{}
	for r, count := range board {
		result = append(result, Route{tribe[r][0], r, tribe[r][1], count})
	}
	sort.Slice(result, func(i, j int) bool {
		a, b := result[i], result[j]
		if a.Count != b.Count {
			return a.Count > b.Count
		}
		if shop[a.Race] != shop[b.Race] {
			return shop[a.Race] > shop[b.Race]
		}
		return a.Name < b.Name
	})
	if len(result) == 0 || result[0].Count <= 1 {
		result = append([]Route{{"混合过渡", "", "先补即时战力，凑到重复触发的成长效果再决定主阵容。", 0}}, result...)
	}
	return result[:min(3, len(result))]
}
func ordinary(c Card) bool { return c.Type == "MINION" && !c.Golden && !has(c, "始终为金色") }
func rank(t Turn, cards []Card, choice bool) []Pick {
	held, family := map[string]int{}, map[string]int{}
	for _, set := range [][]Card{t.Board, t.Hand} {
		for _, v := range set {
			if ordinary(v) {
				held[v.Name]++
			}
			if v.Type == "MINION" {
				for _, r := range races(v) {
					family[r]++
				}
			}
		}
	}
	picks := []Pick{}
	for i, c := range cards {
		p := Pick{Index: i, Label: "过渡", Why: "先看当前战力，保留转型空间。", Cost: c.Cost}
		if c.Type == "MINION" {
			if p.Cost == nil {
				v := 3
				p.Cost = &v
			}
			p.Score = min(24, max(0, c.Attack)+max(1, c.Health)) + min(c.Tier, 7)*2
			if len(t.Board) < 7 {
				p.Score += 9
			}
			p.Why = fmt.Sprintf("可补充 %d/%d 的随从。", c.Attack, c.Health)
			if shield(c) {
				p.Label = "圣盾"
				p.Why = "圣盾能挡下一次伤害，适合先手交换。"
				p.Score += 10
			}
			if has(c, "战吼", "每当", "回合结束", "战斗开始", "亡语", "复仇", "出售", "复生") {
				p.Label = "联动"
				p.Why = "留意触发顺序，先确认能否在本回合获得收益。"
				p.Score += 5
			}
			n := 0
			r := ""
			for _, v := range races(c) {
				if family[v] > n {
					n = family[v]
					r = v
				}
			}
			if n >= 2 {
				p.Label = "同族"
				p.Why = fmt.Sprintf("场上和手里已有 %d 张%s，可沿这个方向补强。", n, tribe[r][0])
				p.Score += min(n, 5) * 4
			}
			if len(t.Board) >= 7 && !has(c, "磁力") {
				p.Score -= 13
				p.Why += " 满场需先腾位。"
			}
			if ordinary(c) && held[c.Name] >= 2 {
				p.Label = "三连"
				p.Why = "已有两张普通版，再拿一张可合成金色。"
				p.Score += 150
			} else if ordinary(c) && held[c.Name] == 1 {
				p.Label = "凑对"
				p.Why = "与已有的普通版组成一对，后续仍需再找一张。"
				p.Score += 15
			}
		} else if c.Type == "BATTLEGROUND_SPELL" || c.Type == "SPELL" {
			p.Label = "法术"
			p.Score = 10 + c.Tier*2
			p.Why = "使用法术无需先卖场上随从。"
			if len(t.Board) >= 7 {
				p.Score += 15
			}
			if len(t.Board) == 0 && has(c, "使一个随从", "友方随从") {
				p.Score -= 20
				p.Why = "先确认有合法的施法目标。"
			}
			if has(c, "铸币", "金币", "刷新", "获取一个") {
				p.Score += 6
				p.Label = "资源"
				p.Why = "先核对法术费用和新增资源，再规划剩余金币。"
			}
		} else if c.Type == "HERO" {
			p.Label = "英雄"
			p.Why = "比较技能条件与自己熟悉的打法。"
		} else {
			p.Label = "特殊"
			p.Why = "特殊效果请以牌面条件为准。"
		}
		if choice {
			p.Cost = nil
		} else if p.Cost != nil && t.Gold != nil && *p.Cost > *t.Gold && !t.Alternate {
			p.Score -= 70
			if p.Label == "三连" {
				p.Label = "冻三连"
			} else {
				p.Label = "缺金币"
			}
			p.Why = fmt.Sprintf("按当前费用还差 %d 金。", *p.Cost-*t.Gold)
		}
		picks = append(picks, p)
	}
	sort.SliceStable(picks, func(i, j int) bool { return picks[i].Score > picks[j].Score })
	return picks
}
func position(t Turn) string {
	if len(t.Board) < 2 {
		return "随从还少，先补场。新随从入场后再调整攻击顺序。"
	}
	var front, back, taunt string
	best := -1
	for _, v := range t.Board {
		if v.Taunt {
			taunt = v.Name
		}
		if has(v, "每当", "在一个友方", "复仇", "在你召唤") && !has(v, "攻击时") {
			if back == "" {
				back = v.Name
			}
			continue
		}
		score := min(v.Attack, 10)
		if shield(v) {
			score += 10
		}
		if has(v, "攻击并消灭", "攻击时", "风怒") {
			score += 7
		}
		if has(v, "亡语") && len(t.Board) < 7 {
			score += 3
		}
		if shieldCount(t.Enemy) > 1 && v.Attack <= 3 {
			score += 16
		}
		if score > best {
			best = score
			front = v.Name
		}
	}
	s := "保护持续触发的随从，优先用前排换掉对方关键单位。"
	if front != "" {
		s = "可让「" + front + "」先攻，尽早发挥攻击效果。"
		if shieldCount(t.Enemy) > 1 {
			s = "上次对手有多张圣盾，可用「" + front + "」试探破盾。"
		}
	}
	if back != "" && back != front {
		s += "把「" + back + "」放靠右，争取更多触发。"
	} else if taunt != "" {
		s += "嘲讽旁尽量别放关键随从。"
	}
	return s
}
func risk(t Turn) string {
	if t.LastMet <= 0 || len(t.Enemy) == 0 {
		return "尚无这个对手的交战记录。先按自己的节奏补强。"
	}
	s := fmt.Sprintf("第 %d 回合交手时见到 %d 个随从。", t.LastMet, len(t.Enemy))
	if n := shieldCount(t.Enemy); n > 0 {
		return s + fmt.Sprintf("当时有 %d 个圣盾，可考虑先破盾。", n)
	}
	for _, c := range t.Enemy {
		if has(c, "相邻", "及其相邻") {
			return s + "曾出现相邻伤害，避免核心紧贴嘲讽。"
		}
	}
	for _, c := range t.Enemy {
		if c.Taunt {
			return s + "曾有嘲讽，注意前排能否处理。"
		}
	}
	return s + "对方可能换过阵容。"
}
func plan(t Turn) Advice {
	a := Advice{Routes: routes(t), Picks: rank(t, t.Shop, false), Choices: rank(t, t.Options, true), Notes: []string{}, Position: position(t), Risk: risk(t)}
	low := t.Life != nil && *t.Life+nval(t.Armor) <= 15
	gold := nval(t.Gold)
	full := len(t.Board) >= 7
	reward := false
	for _, c := range t.Hand {
		if c.Name == "三连奖励" {
			reward = true
		}
	}
	level := t.LevelCost != nil && t.Gold != nil && gold >= *t.LevelCost && t.Tier >= 1 && t.Tier < 6
	switch {
	case t.Alternate:
		a.Economy = "特殊酒馆单独计费，请先看本轮的专用货币。"
	case t.Gold == nil:
		a.Economy = "未读到金币，先在游戏内核对可用资源。"
	case t.Tier >= 6:
		a.Economy = "已达常规六本。把金币留给核心随从和即时强化。"
	case t.LevelCost == nil:
		a.Economy = fmt.Sprintf("约 %d 金。升本费用暂未出现在当前记录里。", gold)
	case !level:
		a.Economy = fmt.Sprintf("升本需 %d 金，尚差 %d 金。", *t.LevelCost, max(0, *t.LevelCost-gold))
	default:
		a.Economy = fmt.Sprintf("升到 %d 本花 %d 金，还剩约 %d 金。", t.Tier+1, *t.LevelCost, gold-*t.LevelCost)
		if low {
			a.Economy += "血量紧张，优先补场。"
		}
	}
	var p Pick
	var name string
	if len(a.Picks) > 0 {
		p = a.Picks[0]
		name = t.Shop[p.Index].Name
	}
	canBuy := name != "" && t.Gold != nil && p.Cost != nil && *p.Cost <= gold && p.Score >= 0
	switch {
	case len(t.Options) > 0:
		top := a.Choices[0]
		a.Title = "比较可选牌"
		a.Reason = "先看「" + t.Options[top.Index].Name + "」。" + top.Why
	case t.Alternate:
		a.Title = "先核对特殊酒馆费用"
		a.Reason = "当前使用另一种资源。优先查看能留到后续回合的效果。"
	case len(t.Hand) >= 10:
		a.Title = "先清出一个手牌位"
		a.Reason = "手牌已满。先打出可用的牌，避免购买或发现时丢失资源。"
	case reward:
		a.Title = "先看三连奖励"
		a.Reason = "奖励已在手，先按牌面等级发现，再决定升本或补场。"
	case p.Label == "三连" && canBuy:
		a.Title = "优先三连「" + name + "」"
		a.Reason = p.Why
	case p.Label == "冻三连":
		a.Title = "可冻结「" + name + "」"
		a.Reason = p.Why + "已有两张普通版，保留商店可在下轮尝试三连。"
	case level && !low && ((full && gold-*t.LevelCost >= 3) || (len(t.Board) >= 3 && gold-*t.LevelCost >= 3 && p.Score < 28)):
		a.Title = fmt.Sprintf("可以先升到 %d 本", t.Tier+1)
		a.Reason = "场上已有战力，升本后仍有购买空间。先处理当前商店，再考虑刷新。"
	case canBuy:
		a.Title = "先看「" + name + "」"
		a.Reason = p.Why
		if p.Cost != nil {
			a.Reason += fmt.Sprintf(" 购入后约剩 %d 金。", gold-*p.Cost)
		}
	case level && !low && full:
		a.Title = fmt.Sprintf("考虑升到 %d 本", t.Tier+1)
		a.Reason = "场面已满且暂无高优先级购买目标。先评估下一位对手的压力。"
	case t.Gold != nil && gold <= 0:
		a.Title = "检查手牌与站位"
		a.Reason = "当前没有可用金币。确认可用的手牌，再决定是否冻结。"
	case t.RollCost != nil && gold >= *t.RollCost+3:
		a.Title = "可刷新一次"
		a.Reason = fmt.Sprintf("刷新花 %d 金，仍可留出 3 金购入随从。", *t.RollCost)
	default:
		a.Title = "先处理手牌与站位"
		a.Reason = "当前商店没有可确认的优先目标。保留能触发成长的随从。"
	}
	if full {
		a.Notes = append(a.Notes, "场上已满。先确认要换下哪一张，再打出新随从。")
	}
	if len(t.Hand) >= 9 {
		a.Notes = append(a.Notes, "手牌接近上限，发现或生成卡牌前留位。")
	}
	if low {
		a.Notes = append(a.Notes, "生命与护甲合计不超过 15，优先即时战力。")
	}
	if len(t.Board) < 7 && len(t.Hand) > 0 {
		for _, c := range t.Hand {
			if c.Type == "MINION" {
				a.Notes = append(a.Notes, "手中的「"+c.Name+"」有空位可以上场。")
				break
			}
		}
	}
	if t.Question != "" {
		keys := func(words ...string) bool {
			for _, s := range words {
				if strings.Contains(t.Question, s) {
					return true
				}
			}
			return false
		}
		switch {
		case keys("卡池", "几张", "余量", "胜率", "概率", "隐藏", "手里有"):
			a.Answer = "只能统计自己持有和公开见过的牌。未公开手牌、卡池余量及精确胜率无法由当前日志确定。"
		case keys("对手", "敌人", "下家"):
			a.Answer = a.Risk + " " + a.Position
		case keys("站位", "先手", "先攻", "摆位"):
			a.Answer = a.Position
		case keys("升", "钱", "经济", "金", "刷新"):
			a.Answer = a.Economy + " " + a.Title + "。" + a.Reason
		case keys("阵容", "方向", "转型", "流派", "体系"):
			a.Answer = a.Routes[0].Name + "方向。" + a.Routes[0].Goal
		case keys("三连", "买", "留", "拿", "推荐", "怎么", "这步", "这一步", "操作", "选择"):
			a.Answer = a.Title + "。" + a.Reason
			if name != "" {
				a.Answer += " 商店首选对比「" + name + "」。" + p.Why
			}
			a.Answer += " " + a.Economy
		default:
			a.Answer = "离线教练支持购买、站位、阵容、升本和对手分析。自由提问可切换为模型问答。"
		}
	}
	return a
}
