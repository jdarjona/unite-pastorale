# Estimation des coûts : base de données active, domaine et HTTPS

**Date de consultation :** 4 décembre 2026  
**Devise :** Neon, Render et Vercel affichent ces tarifs en USD ; la TVA peut s’ajouter selon l’adresse de facturation. Le prix du domaine ci-dessous inclut la TVA.

## Résumé

Pour garder le compute Neon actif tout le mois, le coût de référence minimal est d’environ **19,35 USD/mois**, auxquels s’ajoute le stockage utilisé. Un domaine belge en `.be` coûte **8,39 EUR la première année**, puis **9,47 EUR/an au renouvellement**, selon le tarif consulté chez OVHcloud.

Le certificat TLS/SSL ne devrait rien coûter en plus : Vercel et Render émettent et renouvellent automatiquement des certificats pour les domaines personnalisés.

## Estimation pour Neon

L’offre Free suspend le compute après cinq minutes d’inactivité et ne permet pas de désactiver cette suspension. Avec l’offre Launch, le compute peut rester actif en permanence.

En prenant comme référence le compute minimal de **0,25 CU** et un mois moyen de **730 heures** :

```text
0,25 CU × 730 heures × 0,106 USD/CU-heure = 19,345 USD/mois
```

**Estimation arrondie : 19,35 USD/mois pour le compute seul.** Un compute actif en continu consomme environ 182,5 CU-heures par mois, au-delà des 100 CU-heures mensuelles incluses dans l’offre Free.

Des frais supplémentaires peuvent s’appliquer :

- PostgreSQL : **0,35 USD par Go-mois**.
- Neon Object Storage : **0,023 USD par Go-mois**.
- Transfert réseau public : 500 Go par projet/mois inclus dans Launch, puis **0,09 USD par Go**.
- Les snapshots et la restauration instantanée peuvent également être facturés selon le volume et la configuration.

Le montant réel dépend du stockage et de la puissance de compute nécessaire à la charge de travail. Si le compute minimal est supérieur à 0,25 CU, son coût permanent augmente proportionnellement. L’offre Launch n’inclut pas de SLA de disponibilité. Si un SLA contractuel est nécessaire, l’offre Scale de Neon publie un tarif de compute de 0,222 USD/CU-heure et inclut un SLA. À 0,25 CU en permanence, cela représente environ **40,52 USD/mois pour le compute**, hors stockage et autres usages.

> Un compute « toujours actif » évite sa suspension pour inactivité, mais n’exclut pas la maintenance ni les interruptions. Cela ne constitue pas une garantie de disponibilité.

## Domaine et certificats

| Élément | Coût de référence |
|---|---:|
| Domaine `.be`, première année | 6,99 EUR HT / **8,39 EUR TTC** |
| Renouvellement annuel du `.be` | 7,89 EUR HT / **9,47 EUR TTC** |
| TLS/SSL automatique chez Vercel | **0 USD** supplémentaire |
| TLS/SSL automatique chez Render | **0 USD** supplémentaire |

Le site peut utiliser le domaine principal ou `www`, et l’API un sous-domaine comme `api.exemple.be`. Il faudra ajouter chaque nom de domaine au service d’hébergement correspondant et configurer ses enregistrements DNS. Vercel et Render émettent et renouvellent ensuite leurs certificats automatiquement.

## Scénarios mensuels

Les totaux ci-dessous sont approximatifs, en USD et hors taxes. Le domaine est facturé annuellement en EUR et indiqué séparément.

| Scénario | Services mensuels | Domaine |
|---|---:|---:|
| API Render seule en Starter ; Neon reste en Free et peut se suspendre | **7 USD/mois** tant que Neon reste dans les limites gratuites | 8,39 EUR la première année ; puis 9,47 EUR/an |
| Compute Neon toujours actif ; conserver l’hébergement actuel | **19,35 USD/mois + stockage** | 8,39 EUR la première année ; puis 9,47 EUR/an |
| Compute Neon actif et API Render sans suspension | **26,35 USD/mois + stockage** | 8,39 EUR la première année ; puis 9,47 EUR/an |
| Même scénario avec Vercel Pro, si cette offre est nécessaire | **46,35 USD/mois + stockage** | 8,39 EUR la première année ; puis 9,47 EUR/an |

L’offre Render Starter pour l’API est affichée à **7 USD/mois**. L’API actuellement sur Render Free peut être suspendue après 15 minutes sans trafic et prendre environ une minute à redémarrer.

Dans la première option, Neon reste en Free : son compute peut se suspendre après cinq minutes sans requête et redémarre quand l’API en a besoin, généralement en quelques centaines de millisecondes. Les données de la base sont conservées. Neon peut devenir payant si les limites gratuites de compute, de stockage ou d’autres ressources sont dépassées.

Vercel Hobby coûte 0 USD et peut être conservé si l’utilisation et les limites du projet correspondent à cette offre. Vercel Pro commence à **20 USD/mois par siège développeur** ; ce coût n’est pas obligatoire. Avec Neon toujours actif et Render Starter, le total reste à **26,35 USD/mois + stockage**.

## Conclusion

> [!TIP]
> **Option recommandée pour commencer : Render Starter pour l’API + Neon Free avec suspension automatique.**
>
> Cette option supprime le redémarrage d’environ une minute de l’API, pour **7 USD/mois**, tant que Neon reste dans les limites gratuites. La base peut encore avoir un bref délai de réveil ; ses données restent conservées. Le domaine `.be` coûte **8,39 EUR TTC la première année**, puis **9,47 EUR TTC/an**. Les certificats HTTPS sont inclus et renouvelés automatiquement.

Si l’on souhaite ensuite empêcher aussi la suspension du compute Neon, l’offre Launch ajoute environ **19,35 USD/mois**. Avec Render Starter, le total de référence passe alors à environ **26,35 USD/mois + stockage**. Avant tout changement, vérifier dans Neon le compute et le stockage facturés, puis configurer des alertes de dépenses.

## Sources officielles consultées

- [Neon : tarifs](https://neon.com/pricing.md) — offres, coût par CU-heure et stockage.
- [Neon : Scale to Zero](https://neon.com/docs/introduction/scale-to-zero.md) — offres permettant de désactiver la suspension.
- [Neon : configurer Scale to Zero](https://neon.com/docs/guides/scale-to-zero-guide.md) — réglages et comportement du compute actif.
- [Render : tarifs](https://render.com/pricing) — offres de services et coût du compute.
- [Render : offre gratuite](https://render.com/docs/free) — suspension des services web après 15 minutes et délai de redémarrage.
- [Render : TLS géré](https://render.com/docs/tls) — certificats TLS gratuits et renouvellement automatique.
- [Vercel : tarifs](https://vercel.com/pricing) — offres Hobby et Pro, certificats inclus.
- [Vercel : domaines](https://vercel.com/docs/domains/working-with-domains) — utilisation et configuration des domaines.
- [OVHcloud : domaine `.be`](https://www.ovhcloud.com/fr/domains/tld/be/) — enregistrement et renouvellement, TVA incluse.
