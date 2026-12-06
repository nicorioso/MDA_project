import Link from "next/link";
import { get, type Thread } from "../../api";
import { CharacterLink, Post } from "../../story";

export default async function ThreadPage({ params }: { params: Promise<{ slug: string }> }) {
  const { slug } = await params;
  const thread = await get<Thread>(`/threads/${encodeURIComponent(slug)}`);
  return (
    <>
      <Link className="back" href="/">Volver al muro</Link>
      <h1>Hilo</h1>
      <Post {...thread}>
        <p className="meta">
          {thread.likeCount} Me gusta
          {thread.likes.map(character => (
            <span key={character.id}> · <CharacterLink character={character} /></span>
          ))}
        </p>
      </Post>
      {thread.replies.length > 0 && (
        <>
          <h2 className="reply">Respuestas</h2>
          {thread.replies.map(reply => (
            <Post key={reply.id} {...reply}>
              {reply.clippingSlug && (
                <p><Link href={`/recortes/${reply.clippingSlug}`}>Recorte del jueves</Link></p>
              )}
            </Post>
          ))}
        </>
      )}
    </>
  );
}
