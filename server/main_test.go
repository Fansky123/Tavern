package main

import (
	"io"
	"net/http"
	"net/http/httptest"
	"strings"
	"testing"
)

type transportFunc func(*http.Request) (*http.Response, error)

func (f transportFunc) RoundTrip(r *http.Request) (*http.Response, error) { return f(r) }
func TestReview(t *testing.T) {
	t.Setenv("MIDCODE_API_KEY", "")
	engine := router("test")
	run := func(key, body string) *httptest.ResponseRecorder {
		w := httptest.NewRecorder()
		r := httptest.NewRequest("POST", "/v1/review", strings.NewReader(body))
		r.Header.Set("Authorization", "Bearer "+key)
		engine.ServeHTTP(w, r)
		return w
	}
	if run("bad", "{}").Code != 401 || run("test", "{}").Code != 400 {
		t.Fatal("request validation")
	}
	q := `{"round":4,"question":"test"}`
	if run("test", q).Code != 503 {
		t.Fatal("unexpected AI")
	}
	c := Card{Name: "夺金健将", Type: "MINION", Golden: true}
	if strings.Contains(analyze(Turn{Board: []Card{c, c}, Shop: []Card{c}}), "三连机会") {
		t.Fatal("golden")
	}
	c.Golden = false
	if !strings.Contains(analyze(Turn{Board: []Card{c, c}, Shop: []Card{c}}), "三连机会") {
		t.Fatal("ordinary")
	}
	t.Setenv("MIDCODE_API_KEY", "testkey")
	t.Setenv("MIDCODE_MODEL", "testmodel")
	t.Setenv("MIDCODE_BASE_URL", "https://test.invalid/v1")
	old := http.DefaultTransport
	defer func() { http.DefaultTransport = old }()
	http.DefaultTransport = transportFunc(func(r *http.Request) (*http.Response, error) {
		if r.URL.String() != "https://test.invalid/v1/chat/completions" || r.Header.Get("Authorization") != "Bearer testkey" {
			t.Fatal("request")
		}
		b, _ := io.ReadAll(r.Body)
		if !strings.Contains(string(b), "testmodel") || strings.Contains(string(b), "testkey") {
			t.Fatal("payload")
		}
		return &http.Response{StatusCode: 200, Body: io.NopCloser(strings.NewReader(`{"choices":[{"message":{"content":"评估成功"}}]}`))}, nil
	})
	if w := run("test", q); w.Code != 200 || w.Body.String() != "评估成功" {
		t.Fatal(w.Code)
	}
}
