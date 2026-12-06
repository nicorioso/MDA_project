import Link from "next/link";
import { get, type Clipping } from "../../api";
import { NarrativeTime } from "../../story";

export default async function ClippingPage({ params }: { params: Promise<{ slug: string }> }) {
  const { slug } = await params;
  const clipping = await get<Clipping>(`/clippings/${encodeURIComponent(slug)}`);
  const [headline, ...body] = clipping.text.split(/\r?\n\s*\r?\n/);
  return (
    <>
      <Link className="back" href="/hilos/biblioteca">Volver al hilo</Link>
      <h1>{clipping.title}</h1>
      <div className="panel clipping">
        <NarrativeTime value={clipping.narrativeDate} />
        <h2 className="prose">{headline}</h2>
        {body.map((paragraph, index) => <p className="prose" key={index}>{paragraph}</p>)}
      </div>
    </>
  );
}
