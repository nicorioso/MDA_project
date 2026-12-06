import Link from "next/link";
import { get, type CharacterProfile, type Thread } from "../../api";
import { Avatar } from "../../story";

export default async function CharacterPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  const [character, threads] = await Promise.all([
    get<CharacterProfile>(`/characters/${encodeURIComponent(id)}`),
    get<Thread[]>("/wall"),
  ]);
  const activity = threads.flatMap(thread => [
    ...(thread.author.id === id ? [{ id: thread.slug, slug: thread.slug, text: thread.text }] : []),
    ...thread.replies.filter(reply => reply.author.id === id)
      .map(reply => ({ id: reply.id, slug: thread.slug, text: reply.text })),
  ]);

  return (
    <>
      <Link className="back" href="/personajes">Volver a personajes</Link>
      <h1>{character.name}</h1>
      <article>
        <Avatar character={character} />
        <div className="copy">
          {character.biography && <p className="prose">{character.biography}</p>}
          {activity.map(entry => (
            <p key={entry.id}>
              <Link href={`/hilos/${entry.slug}`}>
                {entry.text}
              </Link>
            </p>
          ))}
        </div>
      </article>
    </>
  );
}
