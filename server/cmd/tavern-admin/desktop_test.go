package main

import (
	"context"
	"encoding/json"
	"io"
	"net"
	"net/http"
	"os"
	"os/exec"
	"path/filepath"
	"strings"
	"sync/atomic"
	"testing"
	"time"
)

// Optional Windows acceptance test. Each run creates a clean database and
// replaces the entire upstream transport so no real AI requests are possible.
func TestDesktopEndToEnd(t *testing.T) {
	exe, proofs := os.Getenv("TAVERN_DESKTOP_EXE"), os.Getenv("TAVERN_DESKTOP_PROOFS")
	if exe == "" || proofs == "" {
		t.Skip("requires built WPF client, coach.exe and local Power.log")
	}
	for _, tier := range []string{"standard", "premium"} {
		t.Run(tier, func(t *testing.T) {
			f := fixture(t)
			f.gift(1000)
			p := pricing()
			p.Enabled = true
			p.Gateway = "https://pay.example.invalid"
			p.Merchant = "9876"
			p.Key = token(26)
			if err := f.writeSetting(1, "pay", 0, p); err != nil {
				t.Fatal(err)
			}
			if e := f.importAI(token(24)); e != nil {
				t.Fatal(e)
			}
			model := sol
			if tier == "premium" {
				model = astra
			}
			response := "本地联调通过。已收到当前局面，测试模型为 " + model + "。"
			want := []string{"这一步应该怎么买？", "开局选英雄", "最优先的一步", "时空扭曲", "三连发现", "最优先的一步"}
			var count atomic.Int32
			f.client.Transport = mockAPI(func(r *http.Request) (*http.Response, error) {
				var v struct{ Model, Input string }
				if e := json.NewDecoder(r.Body).Decode(&v); e != nil {
					return nil, e
				}
				i := int(count.Add(1)) - 1
				if i >= len(want) || v.Model != model || !strings.Contains(v.Input, want[i]) || strings.Contains(v.Input, "牌桌测试员") || !strings.Contains(v.Input, "Board") {
					t.Error("unexpected model or player input")
				}
				if (i == 1 || i == 3 || i == 4) && !strings.Contains(v.Input, "Options") {
					t.Error("missing candidates")
				}
				b, _ := json.Marshal(data{"output_text": response, "usage": data{"input_tokens": 1000, "input_tokens_details": data{"cached_tokens": 200}, "output_tokens": 100, "total_tokens": 1100}})
				return &http.Response{StatusCode: 200, Body: io.NopCloser(strings.NewReader(string(b)))}, nil
			})
			// Simulate the TLS terminator while the WPF test connects via loopback.
			f.origin = "https://127.0.0.1:17818"
			const local = "http://127.0.0.1:17818"
			l, e := net.Listen("tcp", "127.0.0.1:17818")
			if e != nil {
				t.Fatal(e)
			}
			srv := &http.Server{Handler: f.server.routes(), ReadHeaderTimeout: 5 * time.Second}
			go srv.Serve(l)
			defer srv.Close()
			dir := filepath.Join(proofs, tier)
			if e = os.MkdirAll(dir, 0700); e != nil {
				t.Fatal(e)
			}
			ctx, cancel := context.WithTimeout(context.Background(), 75*time.Second)
			defer cancel()
			command := exec.CommandContext(ctx, exe, "--preview", dir)
			command.Env = append(os.Environ(), "TAVERN_PLATFORM="+local, "TAVERN_QA_METERED=1", "TAVERN_QA_DECISIONS=1", "TAVERN_QA_PLAYER=牌桌测试员", "TAVERN_QA_PASSWORD=Test-Account-2026", "TAVERN_QA_TIER="+tier, "TAVERN_QA_REPLY="+response)
			if e = command.Run(); e != nil {
				t.Fatalf("WPF %v, inspect smoke.txt", e)
			}
			if int(count.Load()) != len(want) {
				t.Fatalf("calls = %d", count.Load())
			}
			for _, file := range []string{"smoke.txt", "stream.txt"} {
				if file == "stream.txt" && os.Getenv("TAVERN_QA_LOG") == "" {
					continue
				}
				if b, e := os.ReadFile(filepath.Join(dir, file)); e != nil || string(b) != "OK" {
					t.Fatalf("check failed: %s", file)
				}
			}
			fee := int64(1310000)
			if tier == "premium" {
				fee *= 2
			}
			if f.wallet() != 10_000_000_000-fee*int64(len(want)) {
				t.Fatal("incorrect debit")
			}
			var accepted int
			if e = f.db.QueryRow("SELECT count(*) FROM usage WHERE tier=? AND model=? AND status=200", tier, model).Scan(&accepted); e != nil || accepted != len(want) {
				t.Fatalf("usage mismatch: %d %v", accepted, e)
			}
		})
	}
}
