# Earlier Emberkeep purchase proposal

The current build implements the [Shattered Sky shop and reward catalogue](ShatteredSky.md). This page preserves the earlier cosmetic proposal and its launch checklist.

**Recommendation for launch** — Keep the eight fights, all current outfits, earned diamonds and revives available through play. First test one optional permanent outfit in the existing wardrobe. Keep the store disabled until the restoration and refund tests below pass. The [Android preview](../Builds/Android/Emberkeep-Preview.apk) contains no billing flow. This is a proposal and no product or price has been registered.

## The first offer

| Decision | Proposal for approval |
| --- | --- |
| Product | **Bellkeeper Pack** · `emberkeep.bellkeeper_pack` · one-time, non-consumable |
| What players receive | A new midnight velvet cape with embroidered bells, a chased brass cannon with a swinging bell, and a brief golden chime when Pip wins. Preserve the silhouette, hitboxes and combat sounds. |
| Where to find it | **Collection → Skins → Preview**. Show the real rotating model and a sample of the chime. Make the included items clear. Label the permanent offer separately from diamond prices. No purchase prompts in training, defeat, revive or battle. |
| Test price | US$2.99 as a planning assumption. Confirm markets, taxes and local prices in Console. Use the formatted Play price everywhere. Hide purchase actions if product metadata is unavailable. |
| After purchase | Show **Equip** immediately after verification. Keep the default outfit available. Put **Restore purchases** and a support contact in the wardrobe even if the item leaves sale. |

The current wallet starts with three diamonds, gives one per four egg hits and charges three per revive. Seven outfits cost 6–18 diamonds or unlock through achievements. Preserve those paths. Defer diamond sales until there is an authenticated, recoverable server balance with separate earned and purchased entries, idempotent spending, refund handling and migration from offline play. A repeatable currency grant is hard to restore safely after the player has spent it. Avoid subscriptions, paid random rewards and paid combat boosts for this game.

## Implementation order

1. **Set up the publisher.** Confirm the final package name, publisher account, sales countries, merchant payments profile, tax and payout details, support contact and target ages. Check [Play’s payments policy](https://support.google.com/googleplay/android-developer/answer/10281818?hl=en) and [Families rules](https://support.google.com/googleplay/android-developer/answer/9893335?hl=en). Plan on Google Play Billing for Android digital purchases. Review the privacy policy and Data safety answers before collecting purchase records.
2. **Separate paid ownership from campaign state.** Keep [CampaignSave](../Assets/Emberkeep/Runtime/CampaignSave.cs) independent. Keep earned unlocks and diamond spending in [ProgressBook](../Assets/Emberkeep/Runtime/ProgressBook.cs) and [Diamonds](../Assets/Emberkeep/Runtime/Diamonds.cs). Introduce a small store adapter and entitlement service. Give the new outfit a stable identifier. Resolve ownership in [CollectionMenu](../Assets/Emberkeep/Runtime/CollectionMenu.cs) and [OutfitPreview](../Assets/Emberkeep/Runtime/OutfitPreview.cs) before equipping. A local preference is a cache only. Never reuse an existing achievement bit. A refund of this pack should unequip it without touching earned items, diamonds or the campaign.
3. **Configure the store.** In a billing test build, install a compatible [Unity IAP 5 package](https://docs.unity.com/en-us/iap/set-up-in-app-purchasing) through Package Manager. Register the same product ID and non-consumable type in the [code catalog](https://docs.unity.com/en-us/iap/code-catalog) and Play Console. Activate one purchase option for test countries. Check the final Gradle dependency tree for a single supported Play Billing release. Prefer version 9 when supported. The standard version 8 submission deadline is 31 August 2027. Recheck the [version schedule](https://developer.android.com/google/play/billing/deprecation-faq) for every release. Keep the store out of unsupported builds.
4. **Load and restore.** Obtain `UnityIAPServices.StoreController()`, register purchase, failure, connection and fetch listeners before connecting, then fetch products followed by `FetchPurchases()`. Reconcile existing and unfulfilled orders at start, on reconnect, on return to foreground and on manual [restore](https://docs.unity.com/en-us/iap/restore-purchases). Prevent duplicate subscriptions across scene changes. Keep the full game playable if the store is down. Preserve the last verified offline outfit during transient failures. A new device needs an online restore using the original Play account.
5. **Verify before delivery.** During a purchase disable repeat taps. User cancellation returns to preview. A Google payment in `PENDING` shows **Awaiting payment** and grants nothing. Unity’s [OnPurchasePending](https://docs.unity.com/en-us/iap/purchases) means an order awaits fulfillment. Send the token from the receipt over an authenticated connection to a [verification service](https://docs.unity.com/en-us/iap/receipt-validation). Check the expected package, item, quantity, purchase state and ownership with the Google Play Developer API. Only fulfill `PURCHASED`. Use a globally unique purchase token in a durable transaction recording ownership and delivery together. A repeated callback returns the existing result. Keep credentials on the server and omit receipts and tokens from logs. [Google verification guidance](https://developer.android.com/google/play/billing/security)
6. **Finish once.** Persist the entitlement before confirming a verified Unity order with `ConfirmPurchase`. Use that as the single normal acknowledgement path. Track the actual Play acknowledgement state on the server and retry unresolved orders with backoff. If the client disappears, reconcile with Play and acknowledge a still-unacknowledged verified delivery server-side before the three-day deadline. Never consume this permanent item. Check Play state before retries. Use real-time developer notifications, periodic reconciliation and voided purchases to resolve cancellations, refunds and revocations. [One-time purchase lifecycle](https://developer.android.com/google/play/billing/lifecycle/one-time)

## Release criteria for payments

Use fake catalog and order adapters for editor tests. Then test a Play-installed build with [license testers and test payment methods](https://developer.android.com/google/play/billing/test). A test track alone does not guarantee a free test transaction.

| Test | Required result |
| --- | --- |
| No network, unsupported country, missing product or store outage | No stale price or charge action. Training, campaign and earned skins continue working. |
| Decline, cancel, delayed approval, delayed denial, rapid taps | One checkout at a time. Only a verified approval grants the pack. |
| Kill the app before verification, after recording the grant and before confirmation | On each restart the same order completes once. Check both the ledger and Play acknowledgement status. |
| Reinstall, second device, account switch and already-owned item | Restore on the purchasing account without a second charge. No cross-account grants. |
| Refund, revocation and duplicate notification | Return Pip to a free outfit if needed. Keep the campaign, achievements, other outfits and diamonds unchanged. |
| Tap controls, gamepad, localized price, restricted profiles | Price and product remain legible in both landscape directions. The billing sheet suspends input. Returning cannot fire an egg or repurchase. |

Before enabling the product, approve the art, test price and regions, agree on a recoverable account or store-ownership model, set retention and support procedures, and test the server reconciliation job. Track unresolved orders, failed restores, duplicate grants and time to acknowledgement. Keep a switch to stop new sales while still restoring and fulfilling existing purchases.
