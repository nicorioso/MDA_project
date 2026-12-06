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
        {thread.likedBy && <p className="meta">1 Me gusta · <CharacterLink character={thread.likedBy} /></p>}
      </Post>
      {thread.reply && (
        <>
          <h2 className="reply">Respuestas</h2>
          <Post {...thread.reply}>
            {thread.reply.clippingSlug && (
              <p><a href={`/recortes/${thread.reply.clippingSlug}`}>Recorte del jueves</a></p>
            )}
          </Post>
        </>
      )}
    </>
  );
}
