import Link from "next/link";
import { get, type Thread } from "./api";
import { Post } from "./story";

export default async function Wall() {
  const threads = await get<Thread[]>("/wall");
  return (
    <>
      <h1>Muro</h1>
      {threads.length === 0 && <p className="panel">Todavía no hay publicaciones.</p>}
      {threads.map(thread => (
        <Post key={thread.slug} {...thread}>
          <p className="meta">
            {thread.likeCount > 0 && `${thread.likeCount} Me gusta · `}
            <Link href={`/hilos/${thread.slug}`}>{thread.replies.length === 0 ? "Ver hilo" :
              thread.replies.length === 1 ? "1 respuesta" : `${thread.replies.length} respuestas`}</Link>
          </p>
        </Post>
      ))}
    </>
  );
}
