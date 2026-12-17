package main

import (
	"encoding/json"
	"net/http/httptest"
	"strings"
	"testing"
)

func num(n int) *int { return &n }
func TestPlan(t *testing.T) {
	a := Card{Name: "甲", Type: "MINION", Race: "PIRATE", Attack: 2, Health: 3}
	b := Card{Name: "乙", Type: "MINION", Race: "DRAGON", Attack: 8, Health: 7}
	turn := Turn{Round: 8, Tier: 4, Gold: num(5), LevelCost: num(3), Board: []Card{a, a}, Shop: []Card{b, a}}
	p := plan(turn)
	if p.Picks[0].Index != 1 || p.Picks[0].Label != "三连" || !strings.Contains(p.Title, "甲") || p.Routes[0].Name != "海盗" {
		t.Fatal(p)
	}
	turn.Gold = num(1)
	if !strings.Contains(plan(turn).Title, "冻结") {
		t.Fatal(plan(turn))
	}
	turn.Gold = num(6)
	turn.Hand = []Card{{Name: "三连奖励"}}
	if plan(turn).Title != "先看三连奖励" {
		t.Fatal("reward")
	}
	turn.Hand = nil
	turn.Board[0].Golden = true
	if plan(turn).Picks[0].Label == "三连" {
		t.Fatal("gold cards must not triple")
	}
	turn.LastMet = 2
	turn.Enemy = []Card{{Shield: true}}
	if !strings.Contains(plan(turn).Risk, "第 2 回合") {
		t.Fatal("old opponent")
	}
	turn.Question = "卡池里还有几张"
	if !strings.Contains(plan(turn).Answer, "无法") {
		t.Fatal("no secret information")
	}
	turn.Hand = make([]Card, 10)
	if !strings.Contains(plan(turn).Title, "手牌位") {
		t.Fatal("full hand")
	}
	turn.Alternate = true
	if !strings.Contains(plan(turn).Title, "特殊") {
		t.Fatal("not gold")
	}
	turn.Options = []Card{a, b}
	if len(plan(turn).Choices) != 2 {
		t.Fatal("choices")
	}
}
func TestPlanAPI(t *testing.T) {
	e := router("local")
	for _, tc := range []struct {
		key  string
		want int
	}{{"local", 200}, {"fail", 401}} {
		w := httptest.NewRecorder()
		r := httptest.NewRequest("POST", "/v1/plan", strings.NewReader(toJSON(Turn{Round: 1, Question: "站位"})))
		r.Header.Set("Authorization", "Bearer "+tc.key)
		e.ServeHTTP(w, r)
		if w.Code != tc.want {
			t.Fatal(w.Code)
		}
		if w.Code == 200 {
			var p Advice
			if json.Unmarshal(w.Body.Bytes(), &p) != nil || p.Answer == "" {
				t.Fatal("missing response")
			}
		}
	}
	for _, u := range []string{"https://", "http://a", "https://key@host", "https://test/?token=123"} {
		if validEndpoint(u) {
			t.Fatal(u)
		}
	}
}
