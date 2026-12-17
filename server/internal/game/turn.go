package game

type Card struct {
	Name, Text, Type, Race string
	Golden, Shield, Taunt  bool
	Tier, Attack, Health   int
	Cost                   *int
}
type Turn struct {
	Round, Tier                       int
	Gold                              *int
	Life, Armor, LevelCost, RollCost  *int
	Hero, Opponent                    string
	Alternate                         bool
	LastMet                           int
	Shop, Hand, Board, Enemy, Options []Card
	Question                          string
}

const Instructions = "你是国服炉石酒馆战棋教练。用简体中文在160字内先给具体操作顺序和花费，再解释两条取舍，牌名原样引用。只用这张快照，不虚构卡牌、隐藏手牌、公共池余量、胜率或未来战斗结果。敌方为LastMet回合交手记录，可能已变化。金币为估计。优先核对是否满场、手牌容量和资源。已在手的三连奖励不要假设能随升本改变。回答纯文本。"

func (t Turn) Valid() bool {
	if t.Round < 1 || t.Round > 999 || len(t.Question) > 1800 || len(t.Shop) > 20 || len(t.Hand) > 20 || len(t.Board) > 15 || len(t.Enemy) > 30 || len(t.Options) > 20 || len(t.Hero) > 1500 || len(t.Opponent) > 512 {
		return false
	}
	for _, cards := range [][]Card{t.Shop, t.Board, t.Hand, t.Enemy, t.Options} {
		for _, c := range cards {
			if len(c.Name) > 250 || len(c.Text) > 2400 || len(c.Type) > 96 || len(c.Race) > 120 {
				return false
			}
		}
	}
	return true
}
