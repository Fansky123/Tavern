package main

import (
	"bytes"
	"crypto/rand"
	"encoding/hex"
	"encoding/json"
	"fmt"
	"github.com/gin-gonic/gin"
	"io"
	"net"
	"net/http"
	"net/url"
	"os"
	"strings"
	"tavern/coach/internal/game"
	"time"
)

type Card = game.Card
type Turn = game.Turn

func analyze(t Turn) string {
	have := map[string]int{}
	var notes, matches []string
	for _, cards := range [][]Card{t.Board, t.Hand} {
		for _, c := range cards {
			if c.Name == "三连奖励" {
				notes = append(notes, "手中有三连奖励。先核对奖励牌面上的发现等级，再决定是否升本。")
			}
			if c.Type == "MINION" && !c.Golden {
				have[c.Name]++
			}
		}
	}
	for _, c := range t.Shop {
		if c.Golden || c.Type != "MINION" {
			continue
		}
		if have[c.Name] == 2 {
			matches = append(matches, "商店里的"+c.Name+"与已有两张普通随从同名，存在三连机会。")
		} else if have[c.Name] == 1 {
			matches = append(matches, "商店里有同名的"+c.Name+"，已有一张普通版。")
		}
	}
	if len(matches) > 0 {
		notes = append(notes, matches[0])
	}
	if len(t.Board) >= 7 {
		notes = append(notes, "场上已满。复盘战吼和发现的顺序时，要考虑需要让出的位置。")
	}
	if len(t.Hand) >= 9 {
		notes = append(notes, "手牌接近上限，留意额外生成的牌。")
	}
	if len(notes) == 0 {
		if len(t.Board) == 0 {
			notes = append(notes, "当前未见己方随从。点选商店卡牌可比较种族与基础效果。")
		} else {
			notes = append(notes, fmt.Sprintf("场上有 %d 个随从，手中有 %d 张牌。当前商店未发现普通随从的同名配对。", len(t.Board), len(t.Hand)))
		}
	}
	return strings.Join(notes, "\n\n")
}
func configured() bool { return os.Getenv("MIDCODE_API_KEY") != "" && os.Getenv("MIDCODE_MODEL") != "" }
func ask(c *gin.Context, t Turn) {
	if !configured() {
		c.String(503, "未配置 MIDCODE 模型及密钥。")
		return
	}
	url := strings.TrimRight(os.Getenv("MIDCODE_BASE_URL"), "/")
	if url == "" {
		url = "https://midcode.cc/v1"
	}
	if !validEndpoint(url) {
		c.String(400, "服务地址需要使用 HTTPS")
		return
	}
	body, _ := json.Marshal(map[string]any{"model": os.Getenv("MIDCODE_MODEL"), "messages": []map[string]string{
		{"role": "system", "content": game.Instructions},
		{"role": "user", "content": toJSON(t)}}})
	req, err := http.NewRequestWithContext(c.Request.Context(), "POST", url+"/chat/completions", bytes.NewReader(body))
	if err != nil {
		c.String(400, "服务地址无效")
		return
	}
	req.Header.Set("Content-Type", "application/json")
	req.Header.Set("Authorization", "Bearer "+os.Getenv("MIDCODE_API_KEY"))
	cl := http.Client{Timeout: 40 * time.Second, CheckRedirect: func(*http.Request, []*http.Request) error { return http.ErrUseLastResponse }}
	resp, err := cl.Do(req)
	if err != nil {
		c.String(502, "无法连接模型服务")
		return
	}
	defer resp.Body.Close()
	if resp.StatusCode != 200 {
		c.String(502, "模型服务返回 %d", resp.StatusCode)
		return
	}
	var result struct {
		Choices []struct{ Message struct{ Content string } }
	}
	if json.NewDecoder(io.LimitReader(resp.Body, 1<<20)).Decode(&result) != nil || len(result.Choices) == 0 || result.Choices[0].Message.Content == "" {
		c.String(502, "模型未返回文本")
		return
	}
	c.String(200, "%s", result.Choices[0].Message.Content)
}
func toJSON(t Turn) string { v, _ := json.Marshal(t); return string(v) }
func validEndpoint(s string) bool {
	u, err := url.Parse(s)
	return err == nil && u.Scheme == "https" && u.Hostname() != "" && u.User == nil && u.RawQuery == "" && u.Fragment == ""
}
func router(key string) *gin.Engine {
	gin.SetMode(gin.ReleaseMode)
	r := gin.New()
	r.Use(func(c *gin.Context) {
		if c.GetHeader("Authorization") != "Bearer "+key {
			c.AbortWithStatus(401)
			return
		}
		c.Request.Body = http.MaxBytesReader(c.Writer, c.Request.Body, 65536)
	})
	r.POST("/v1/plan", func(c *gin.Context) {
		var t Turn
		if c.ShouldBindJSON(&t) != nil || t.Round < 1 || len(t.Question) > 1800 || len(t.Shop) > 20 || len(t.Board) > 15 || len(t.Hand) > 20 || len(t.Options) > 20 {
			c.String(400, "快照或问题无效")
			return
		}
		c.JSON(200, plan(t))
	})
	r.POST("/v1/review", func(c *gin.Context) {
		var t Turn
		if c.ShouldBindJSON(&t) != nil || t.Round < 1 || len(t.Question) > 1800 {
			c.String(400, "快照或问题无效")
			return
		}
		if strings.TrimSpace(t.Question) != "" {
			ask(c, t)
			return
		}
		c.String(200, "%s", analyze(t))
	})
	return r
}
func main() {
	listener, err := net.Listen("tcp4", "127.0.0.1:0")
	if err != nil {
		panic(err)
	}
	key := hex.EncodeToString(randBytes(32))
	srv := http.Server{Handler: router(key), ReadHeaderTimeout: 3 * time.Second, ReadTimeout: 5 * time.Second, WriteTimeout: 46 * time.Second}
	fmt.Printf("%s %s %t\n", listener.Addr(), key, configured())
	go func() { io.Copy(io.Discard, os.Stdin); srv.Close() }()
	srv.Serve(listener)
}
func randBytes(n int) []byte {
	p := make([]byte, n)
	if _, e := rand.Read(p); e != nil {
		panic(e)
	}
	return p
}
