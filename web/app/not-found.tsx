import Link from "next/link";

export default function NotFound() {
  return (
    <>
      <h1>Página no disponible</h1>
      <p className="panel"><Link href="/">Volver al muro</Link></p>
    </>
  );
}
