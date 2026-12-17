"use client";

import { useEffect, useState } from "react";

type HealthStatus = { status: string; timestamp: string };

export default function Home() {
  const [health, setHealth] = useState<HealthStatus | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5150";
    fetch(`${apiUrl}/health`)
      .then((res) => {
        if (!res.ok) throw new Error(`API responded with ${res.status}`);
        return res.json();
      })
      .then(setHealth)
      .catch((err) => setError(err.message));
  }, []);

  return (
    <div className="flex min-h-screen flex-col items-center justify-center gap-4 bg-zinc-50 font-sans dark:bg-black">
      <h1 className="text-3xl font-semibold text-black dark:text-zinc-50">
        KnowledgeHub
      </h1>
      {health?.status === "healthy" && (
        <p className="text-lg text-green-600">
          API is {health.status} — {new Date(health.timestamp).toLocaleString()}
        </p>
      )}
      {health && health.status !== "healthy" && (
        <p className="text-lg text-red-600">
          API is {health.status} — {new Date(health.timestamp).toLocaleString()}
        </p>
      )}
      {error && (
        <p className="text-lg text-red-600">
          Could not reach API: {error}
        </p>
      )}
      {!health && !error && (
        <p className="text-lg text-zinc-500">Checking API status…</p>
      )}
    </div>
  );
}
