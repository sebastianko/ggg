window.gggPriceChart = (() => {
  const charts = new Map();

  const toTime = (t) => {
    const s = String(t);
    const iso = /Z$|[+-]\d\d:\d\d$/.test(s) ? s : s + 'Z';
    return Math.floor(new Date(iso).getTime() / 1000);
  };

  const uniqueAscending = (arr) => {
    const out = [];
    let last = -1;
    arr.sort((a, b) => a.time - b.time).forEach((p) => {
      if (p.time > last) { out.push(p); last = p.time; }
    });
    return out;
  };

  const dispose = (id) => {
    const c = charts.get(id);
    if (c) { c.remove(); charts.delete(id); }
  };

  const render = (id, payload) => {
    const el = document.getElementById(id);
    const lc = window.LightweightCharts;
    if (!el || !lc) return false;
    dispose(id);

    const chart = lc.createChart(el, {
      autoSize: true,
      timeScale: { timeVisible: true, secondsVisible: false }
    });

    if (payload.candles && payload.candles.length) {
      const s = chart.addSeries(lc.CandlestickSeries, {});
      s.setData(uniqueAscending(payload.candles.map((c) => ({
        time: toTime(c.timeUtc), open: c.open, high: c.high, low: c.low, close: c.close
      }))));
    } else if (payload.line && payload.line.length) {
      const s = chart.addSeries(lc.LineSeries, {});
      s.setData(uniqueAscending(payload.line.map((p) => ({ time: toTime(p.timeUtc), value: p.value }))));
    }

    (payload.overlays || []).forEach((o) => {
      const s = chart.addSeries(lc.LineSeries, { lineWidth: 1, title: o.name });
      s.setData(uniqueAscending(o.points.map((p) => ({ time: toTime(p.timeUtc), value: p.value }))));
    });

    chart.timeScale().fitContent();
    charts.set(id, chart);
    return true;
  };

  return { render, dispose };
})();
