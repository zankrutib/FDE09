import { useEffect, useState } from "react";

const badge = (ok) => ({
  display: "inline-block",
  minWidth: 48,
  padding: "2px 10px",
  borderRadius: 12,
  color: "#fff",
  fontWeight: 600,
  fontSize: 13,
  textAlign: "center",
  background: ok ? "#2e7d32" : "#c62828",
});

export default function HealthCard() {
  const [checks, setChecks] = useState(null);
  const [error, setError] = useState(null);
  const [loading, setLoading] = useState(false);

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await fetch("/api/health");
      if (!res.ok) throw new Error(`HTTP ${res.status}`);
      setChecks(await res.json());
    } catch (e) {
      setChecks(null);
      setError(e.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    load();
  }, []);

  return (
    <section style={{ border: "1px solid #ddd", borderRadius: 8, padding: 16 }}>
      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
        <h2 style={{ margin: 0, fontSize: 18 }}>Environment health</h2>
        <button onClick={load} disabled={loading}>{loading ? "Checking..." : "Re-check"}</button>
      </div>
      {error && <p style={{ color: "#c62828" }}>Could not reach the API: {error}</p>}
      {checks && (
        <ul style={{ listStyle: "none", padding: 0, margin: "12px 0 0" }}>
          {checks.map((c) => (
            <li key={c.name} style={{ display: "flex", gap: 12, alignItems: "baseline", padding: "6px 0" }}>
              <span style={badge(c.ok)}>{c.ok ? "PASS" : "FAIL"}</span>
              <strong style={{ minWidth: 90 }}>{c.name}</strong>
              <span style={{ color: "#555" }}>{c.detail}</span>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
