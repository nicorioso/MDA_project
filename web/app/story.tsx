import Image from "next/image";
import Link from "next/link";
import type { ReactNode } from "react";
import type { Character } from "./api";

const dateFormat = new Intl.DateTimeFormat("es-CO", {
  day: "numeric",
  month: "short",
  year: "numeric",
  timeZone: "UTC",
});

export function NarrativeTime({ value }: { value: string }) {
  const date = dateFormat.format(new Date(`${value.slice(0, 10)}T00:00:00Z`));
  const time = value.slice(11, 16);
  return <time className="meta" dateTime={value}>{date}{time && ` · ${time}`}</time>;
}

export function Avatar({ character, size = 52 }: { character: Character; size?: number }) {
  if (character.id === "thomas" || character.id === "charlotte") {
    return <Image src={`/${character.id}.jpg`} alt="" width={size} height={size} />;
  }

  return <span className="default-avatar" style={{ width: size, height: size }} aria-hidden="true" />;
}

export function CharacterLink({ character }: { character: Character }) {
  return <Link href={`/personajes/${character.id}`}>{character.name}</Link>;
}

export function CharacterList({ characters }: { characters: Character[] }) {
  return (
    <div className="panel">
      {characters.map(character => (
        <div className="person" key={character.id}>
          <Avatar character={character} size={38} />
          <CharacterLink character={character} />
        </div>
      ))}
    </div>
  );
}

export function Post({
  author, text, narrativeAt, children,
}: { author: Character; text: string; narrativeAt: string; children?: ReactNode }) {
  return (
    <article>
      <Avatar character={author} />
      <div className="copy">
        <strong><CharacterLink character={author} /></strong>
        <NarrativeTime value={narrativeAt} />
        <p className="prose">{text}</p>
        {children}
      </div>
    </article>
  );
}
