import Link from "next/link";
import { get, type Character, type Thread } from "../../api";
import { Avatar } from "../../story";

export default async function CharacterPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  const [character, threads] = await Promise.all([
    get<Character>(`/characters/${encodeURIComponent(id)}`),
    get<Thread[]>("/wall"),
  ]);
  const thread = threads.find(item => item.author.id === id || item.reply?.author.id === id);

  return (
    <>
      <Link className="back" href="/personajes">Volver a personajes</Link>
      <h1>{character.name}</h1>
      <article>
        <Avatar character={character} />
        {thread && (
          <Link href={`/hilos/${thread.slug}`}>
            {thread.author.id === id ? thread.text : "Respuesta en el hilo de Thomas"}
          </Link>
        )}
      </article>
    </>
  );
}
