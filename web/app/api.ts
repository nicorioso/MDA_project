import "server-only";
import { notFound } from "next/navigation";

export type Character = { id: string; name: string };
export type CharacterProfile = Character & { biography: string };
export type Reply = {
  id: string;
  author: Character;
  text: string;
  narrativeAt: string;
  clippingSlug: string | null;
  clippingTitle: string | null;
};
export type Thread = {
  slug: string;
  author: Character;
  text: string;
  narrativeAt: string;
  likes: Character[];
  likeCount: number;
  replies: Reply[];
  clipping: { slug: string; title: string } | null;
};
export type Clipping = { title: string; text: string; narrativeDate: string; postSlug: string };

export async function get<T>(path: string): Promise<T> {
  const api = process.env.MDA_API_URL ?? "http://127.0.0.1:5101";
  const response = await fetch(new URL(path, api), { cache: "no-store" });
  if (response.status === 404) notFound();
  if (!response.ok) throw new Error(`La API de MDA respondió ${response.status}.`);
  return response.json() as Promise<T>;
}
