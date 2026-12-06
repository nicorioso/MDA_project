import "server-only";
import { notFound } from "next/navigation";

export type Character = { id: string; name: string };
export type CharacterProfile = Character & { biography: string };
export type Reply = {
  author: Character;
  text: string;
  narrativeAt: string;
  clippingSlug: string | null;
};
export type Thread = {
  slug: string;
  author: Character;
  text: string;
  narrativeAt: string;
  likedBy: Character | null;
  reply: Reply | null;
};
export type Clipping = { title: string; text: string; narrativeDate: string };

export async function get<T>(path: string): Promise<T> {
  const api = process.env.MDA_API_URL ?? "http://127.0.0.1:5101";
  const response = await fetch(new URL(path, api), { cache: "no-store" });
  if (response.status === 404) notFound();
  if (!response.ok) throw new Error(`La API de MDA respondió ${response.status}.`);
  return response.json() as Promise<T>;
}
