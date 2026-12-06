import type { Metadata } from "next";
import Link from "next/link";
import type { ReactNode } from "react";
import { get, type Character } from "./api";
import { CharacterList } from "./story";
import "./style.css";

export const metadata: Metadata = { title: "MDA" };
export const dynamic = "force-dynamic";

export default async function Layout({ children }: { children: ReactNode }) {
  const characters = await get<Character[]>("/characters");
  return (
    <html lang="es">
      <body>
        <header>
          <div className="bar">
            <Link className="brand" href="/">MDA</Link>
            <nav aria-label="Principal">
              <Link href="/">Inicio</Link>
              <Link href="/personajes">Personajes</Link>
            </nav>
          </div>
        </header>
        <div className="layout">
          <main>{children}</main>
          <aside aria-label="Personajes">
            <h2>Personajes</h2>
            <CharacterList characters={characters} />
          </aside>
        </div>
      </body>
    </html>
  );
}
