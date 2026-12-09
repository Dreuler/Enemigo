using UnityEngine;
// Anthony Felix Villegas  LLanos 
// Materia : Diseño y Animacion 
// ING : Alejadnro Falcones 
// Enemigo: Patrulla (PingPong A<->B) -> Detecta (Looking) -> Persigue (Follower)
//          -> Abandona (territorio / distancia) -> Regresa al segmento A-B -> Patrulla.
public class EnemyPatrolChase : MonoBehaviour
{
    private enum Estado { Patrullando, Pausa, Persiguiendo, Buscando, Regresando }

    [Header("Patrulla (PingPong)")]
    [SerializeField] private Transform posA;
    [SerializeField] private Transform posB;
    [SerializeField] private float speed = 3f;

    [Header("Pausas")]
    [Tooltip("Segundos que se queda quieto al llegar a PosA o PosB.")]
    [SerializeField] private float tiempoPausa = 2f;
    [Tooltip("Segundos que se queda quieto 'buscando' al perder al jugador antes de regresar.")]
    [SerializeField] private float pausaAlPerderJugador = 1.5f;
    private float temporizadorPausa;

    [Header("Persecucion (Follower)")]
    [SerializeField] private Transform targetCharacter;
    [SerializeField] private float chaseSpeed = 5f;
    [SerializeField] private float minDistance = 1.5f;      // no avanza si esta mas cerca que esto
     
    [Header("Deteccion (Looking)")]
    [Range(1f, 360f)]
    [SerializeField] private float fieldOfView = 90f;       // angulo total del campo visual
    [SerializeField] private float detectionDistance = 8f;  // alcance maximo de deteccion

    [Header("Abandono de la persecucion")]
    [SerializeField] private float territoryRadius = 10f;   // X (opcion B): max. distancia al segmento A-B
    [SerializeField] private float loseDistance = 15f;      // X (opcion A): max. distancia al personaje

    [Header("Otros")]
    [SerializeField] private bool useTerritory = false;
    [SerializeField] private float turnSpeed = 8f;
    [SerializeField] private float loseDelay = 3f;   // segundos fuera de rango antes de soltarlo
private float lostTimer;
    private Estado estado = Estado.Patrullando;
    private Vector3 target;        // destino actual del PingPong
    private Vector3 returnPoint;   // punto del segmento al que debe volver

    void Start()
    {
        if (posA == null || posB == null)
        {
            Debug.LogError("Asigna posA y posB en el Inspector.", this);
            enabled = false;
            return;
        }

        if (targetCharacter == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) targetCharacter = p.transform;
        }

        target = posB.position;
    }

    void Update()
    {
        switch (estado)
        {
            case Estado.Patrullando:
           PingPong();
              if (Looking()) { lostTimer = 0f; estado = Estado.Persiguiendo; }
                 break;

            case Estado.Pausa:
                // Quieto en el extremo, pero sigue vigilando
                temporizadorPausa += Time.deltaTime;
                if (Looking()) { lostTimer = 0f; estado = Estado.Persiguiendo; }
                else if (temporizadorPausa >= tiempoPausa) estado = Estado.Patrullando;
                break;

            case Estado.Persiguiendo:
                Follower();
                if (DebeAbandonar())
                {
                    returnPoint = ClosestPointOnPatrol(transform.position);
                    temporizadorPausa = 0f;
                    estado = Estado.Buscando;
                }
                break;

            case Estado.Buscando:
                // Pausa tras perder al jugador; si lo vuelve a ver, lo persigue otra vez
                temporizadorPausa += Time.deltaTime;
                if (Looking()) { lostTimer = 0f; estado = Estado.Persiguiendo; }
                else if (temporizadorPausa >= pausaAlPerderJugador) estado = Estado.Regresando;
                break;

            case Estado.Regresando:
                // Durante el retorno NO se evalua Looking(): evita cambios de estado repetitivos.
                if (MoveTo(returnPoint, speed))
                    estado = Estado.Patrullando;   // reanuda PingPong() hacia 'target'
                break;
        }
    }

    // ---------------- Comportamientos ----------------

    private void PingPong()
    {
        if (MoveTo(target, speed))
        {
            target = (target == posB.position) ? posA.position : posB.position;

            // Llego a un extremo: hace una pausa
            temporizadorPausa = 0f;
            estado = Estado.Pausa;
        }
    }

    private void Follower()
    {
        if (targetCharacter == null) return;

        Vector3 direction = FlatDelta(targetCharacter.position);

        if (direction.sqrMagnitude > minDistance * minDistance)
            MoveTo(targetCharacter.position, chaseSpeed);
        else
            Face(targetCharacter.position);   // dentro de la distancia minima: no avanza
    }

    // ---------------- Deteccion ----------------

    private bool Looking()
    {
        if (targetCharacter == null) return false;

        Vector3 toTarget = FlatDelta(targetCharacter.position);
        float sqrDist = toTarget.sqrMagnitude;

        if (sqrDist > detectionDistance * detectionDistance) return false;  // fuera de alcance
        if (sqrDist < 0.0001f) return true;   // distancia cero: no se puede normalizar; esta encima :D

        Vector3 fwd = transform.forward;
        fwd.y = 0f;
        fwd.Normalize();

        // Umbral = cos(mitad del angulo). Con 90 grados -> cos(45) = 0.707
        float threshold = Mathf.Cos(fieldOfView * 0.5f * Mathf.Deg2Rad);
        float dot = Vector3.Dot(fwd, toTarget.normalized);

        return dot >= threshold;
    }

    // ---------------- Condicion de abandono ----------------
    // Combina B (enemigo fuera de su territorio) y A (personaje demasiado lejos).

  private bool DebeAbandonar()
{
    // B: territorio (opcional)
          if (useTerritory)
    {
        Vector3 closest = ClosestPointOnPatrol(transform.position);
        Vector3 fromRoute = closest - transform.position;
        fromRoute.y = 0f;
        if (fromRoute.sqrMagnitude > territoryRadius * territoryRadius) return true;
    }

    // A: el personaje se alejo demasiado durante 'loseDelay' segundos seguidos
    if (targetCharacter == null) return true;

    bool tooFar = FlatDelta(targetCharacter.position).sqrMagnitude > loseDistance * loseDistance;
    if (tooFar) lostTimer += Time.deltaTime;
    else lostTimer = 0f;

    return lostTimer >= loseDelay;
}
    

    // Punto mas cercano de 'p' sobre el segmento A-B (proyeccion con Dot + Clamp01)
    private Vector3 ClosestPointOnPatrol(Vector3 p)
    {
        Vector3 a = posA.position;
        Vector3 ab = posB.position - a;
        float sqrLen = ab.sqrMagnitude;
        if (sqrLen < 0.0001f) return a;

        float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / sqrLen);
        return a + ab * t;
    }

    // ---------------- Utilidades ----------------

    // Mueve en X/Z hacia el destino. Devuelve true al llegar.
    private bool MoveTo(Vector3 dest, float spd)
    {
        dest.y = transform.position.y;
        transform.position = Vector3.MoveTowards(transform.position, dest, spd * Time.deltaTime);
        Face(dest);
        return (dest - transform.position).sqrMagnitude < .001f;
    }

    private void Face(Vector3 dest)
    {
        Vector3 dir = dest - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < .0001f) return;
        Quaternion rot = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, rot, turnSpeed * Time.deltaTime);
    }

    // Vector desde el enemigo hasta 'pos', ignorando la altura
    private Vector3 FlatDelta(Vector3 pos)
    {
        Vector3 d = pos - transform.position;
        d.y = 0f;
        return d;
    }

    // ---------------- Gizmos ----------------

    private void OnDrawGizmos()
    {
        if (posA != null && posB != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(posA.position, 0.25f);
            Gizmos.DrawSphere(posB.position, 0.25f);
            Gizmos.DrawLine(posA.position, posB.position);

            // Territorio (opcion B): radio alrededor de los extremos
            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireSphere(posA.position, territoryRadius);
            Gizmos.DrawWireSphere(posB.position, territoryRadius);
        }

        // Alcance de deteccion y cono de vision
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionDistance);

        Vector3 fwd = transform.forward;
        Vector3 left = Quaternion.Euler(0f, -fieldOfView * 0.5f, 0f) * fwd;
        Vector3 right = Quaternion.Euler(0f, fieldOfView * 0.5f, 0f) * fwd;
        Gizmos.DrawLine(transform.position, transform.position + left * detectionDistance);
        Gizmos.DrawLine(transform.position, transform.position + right * detectionDistance);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, loseDistance);
    }
}