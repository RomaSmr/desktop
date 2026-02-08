# views.py

from rest_framework.views import APIView
from rest_framework.response import Response
from rest_framework import status
from django.contrib.auth.hashers import make_password, check_password
from .models import User, Client, Order, OrderItem, File, Equipment 
from rest_framework_simplejwt.tokens import RefreshToken
from rest_framework.permissions import AllowAny, IsAuthenticated
from uuid import UUID
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.fonts import addMapping
from reportlab.lib.styles import getSampleStyleSheet
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, PageBreak
from reportlab.lib.pagesizes import landscape, A4
from reportlab.lib import colors
from reportlab.lib.units import inch
from reportlab.lib.utils import simpleSplit
from django.http import HttpResponse
from django.views import View
from rest_framework.views import APIView
from rest_framework.permissions import AllowAny
from .models import Order
from datetime import datetime
from io import BytesIO
from datetime import timedelta
from django.db.models.functions import TruncDate
from django.utils import timezone
from django.db.models import Count

# Утилита для валидации UUID
def is_valid_uuid(val):
    try:
        UUID(str(val))
        return True
    except (ValueError, TypeError):
        return False


class RegisterAPIView(APIView):
    permission_classes = [AllowAny]

    def post(self, request):
        login = request.data.get("login")
        password = request.data.get("password")
        full_name = request.data.get("full_name", "")
        role = request.data.get("role")
        email = request.data.get("email", "")

        if not login or not password or not role:
            return Response(
                {"error": "Логин, пароль и роль обязательны."},
                status=status.HTTP_400_BAD_REQUEST,
            )

        if User.objects.filter(login=login).exists():
            return Response(
                {"error": "Пользователь с таким логином уже существует."},
                status=status.HTTP_400_BAD_REQUEST,
            )

        valid_roles = ["Manager", "Supervisor", "Technologist"]
        if role not in valid_roles:
            return Response(
                {"error": f'Роль должна быть одной из: {", ".join(valid_roles)}'},
                status=status.HTTP_400_BAD_REQUEST,
            )

        password_hash = make_password(password)

        user = User.objects.create(
            login=login,
            password_hash=password_hash,
            full_name=full_name,
            role=role,
            email=email,
        )

        return Response(
            {
                "id": str(user.id),
                "login": user.login,
                "role": user.role,
                "message": "Пользователь успешно зарегистрирован.",
            },
            status=status.HTTP_201_CREATED,
        )


class LoginAPIView(APIView):
    permission_classes = [AllowAny]

    def post(self, request):
        login = request.data.get("login")
        password = request.data.get("password")

        if not login or not password:
            return Response(
                {"error": "Логин и пароль обязательны."},
                status=status.HTTP_400_BAD_REQUEST,
            )

        try:
            user = User.objects.get(login=login)
        except User.DoesNotExist:
            return Response(
                {"error": "Неверный логин или пароль."},
                status=status.HTTP_401_UNAUTHORIZED,
            )

        if not check_password(password, user.password_hash):
            return Response(
                {"error": "Неверный логин или пароль."},
                status=status.HTTP_401_UNAUTHORIZED,
            )

        refresh = RefreshToken.for_user(user)
        return Response(
            {
                "refresh": str(refresh),
                "access": str(refresh.access_token),
                "user": {
                    "id": str(user.id),
                    "login": user.login,
                    "full_name": user.full_name,
                    "role": user.role,
                    "email": user.email,
                },
            },
            status=status.HTTP_200_OK,
        )


class OrderCreateAPIView(APIView):
    permission_classes = [AllowAny]

    def post(self, request):
        number = request.data.get("number")
        client_id = request.data.get("client_id")
        foreman_id = request.data.get("foreman_id")
        order_status = request.data.get("status", "Pending")
        priority = request.data.get("priority", "Medium")
        deadline = request.data.get("deadline")

        # Получаем клиента и прораба без валидации
        try:
            client = Client.objects.get(id=UUID(str(client_id))) if client_id else None
        except Exception:
            client = None

        try:
            foreman = User.objects.get(id=UUID(str(foreman_id))) if foreman_id else None
        except Exception:
            foreman = None

        # Создаём заказ
        order = Order.objects.create(
            number=number,
            client=client,
            foreman=foreman,
            status=order_status,
            priority=priority,
            deadline=deadline,
        )

        items_data = request.data.get("items", [])
        for item in items_data:
            part_name = item.get("part_name")
            quantity = item.get("quantity")
            blueprint_file_id = item.get("blueprint_file_id")

            # Получаем файл без валидации
            try:
                blueprint_file = (
                    File.objects.get(id=UUID(str(blueprint_file_id)))
                    if blueprint_file_id
                    else None
                )
            except Exception:
                blueprint_file = None

            OrderItem.objects.create(
                order=order,
                part_name=part_name,
                material=item.get("material"),
                quantity=quantity,
                blueprint_file=blueprint_file,
                notes=item.get("notes"),
            )

        return Response(
            {
                "id": str(order.id),
                "number": order.number,
                "client": order.client.name if order.client else None,
                "status": order.status,
                "priority": order.priority,
                "deadline": order.deadline,
                "foreman": order.foreman.full_name if order.foreman else None,
                "items_count": len(items_data),
                "message": "Заказ успешно создан.",
            },
            status=status.HTTP_201_CREATED,
        )


class OrderListAPIView(APIView):
    permission_classes = [AllowAny]

    def get(self, request):
        orders = (
            Order.objects.select_related("client", "foreman")
            .prefetch_related("items")  # важно: items — related_name из OrderItem.order
            .all()
            .order_by("-created_at")
        )

        result = []
        for order in orders:
            result.append(
                {
                    "id": str(order.id),
                    "number": order.number,
                    "client": (
                        {
                            "id": str(order.client.id),
                            "name": order.client.name,
                            "contact_person": order.client.contact_person,
                            "phone": order.client.phone,
                            "email": order.client.email,
                        }
                        if order.client
                        else None
                    ),
                    "status": order.status,
                    "priority": order.priority,
                    "deadline": order.deadline,
                    "foreman": (
                        {
                            "id": str(order.foreman.id),
                            "full_name": order.foreman.full_name,
                            "role": order.foreman.role,
                        }
                        if order.foreman
                        else None
                    ),
                    "created_at": order.created_at,
                    "updated_at": order.updated_at,
                    "completed_at": order.completed_at,
                    "items": [
                        {
                            "part_name": item.part_name,
                            "material": item.material,
                            "quantity": item.quantity,
                            "blueprint_file": (
                                {
                                    "id": str(item.blueprint_file.id),
                                    "filename": item.blueprint_file.filename,
                                }
                                if item.blueprint_file
                                else None
                            ),
                            "notes": item.notes,
                        }
                        for item in order.items.all()  # Исправлено: было `item.items`, теперь `order.items`
                    ],
                }
            )

        return Response(result, status=status.HTTP_200_OK)


class ClientListAPIView(APIView):
    permission_classes = [AllowAny]

    def get(self, request):
        clients = Client.objects.all().order_by("name")
        result = [
            {
                "id": str(client.id),
                "name": client.name,
                "contact_person": client.contact_person,
                "phone": client.phone,
                "email": client.email,
            }
            for client in clients
        ]
        return Response(result, status=status.HTTP_200_OK)


class ClientCreateAPIView(APIView):
    permission_classes = [AllowAny]

    def post(self, request):
        name = request.data.get("name")
        contact_person = request.data.get("contact_person", "")
        phone = request.data.get("phone", "")
        email = request.data.get("email", "")

        if not name:
            return Response(
                {"error": "Имя клиента обязательно."},
                status=status.HTTP_400_BAD_REQUEST,
            )

        if Client.objects.filter(name=name).exists():
            return Response(
                {"error": "Клиент с таким именем уже существует."},
                status=status.HTTP_400_BAD_REQUEST,
            )

        client = Client.objects.create(
            name=name,
            contact_person=contact_person,
            phone=phone,
            email=email,
        )

        return Response(
            {
                "id": str(client.id),
                "name": client.name,
                "contact_person": client.contact_person,
                "phone": client.phone,
                "email": client.email,
                "message": "Клиент успешно создан.",
            },
            status=status.HTTP_201_CREATED,
        )


class EquipmentListAPIView(APIView):
    permission_classes = [AllowAny]

    def get(self, request):
        equipments = Equipment.objects.all().order_by("name")

        result = [
            {
                "id": str(equipment.id),
                "name": equipment.name,
                "type": equipment.type,
                "status": equipment.status,
                "last_maintenance": equipment.last_maintenance,
                "notes": equipment.notes,
            }
            for equipment in equipments
        ]

        return Response(result, status=status.HTTP_200_OK)
    

class OrderExportPDFView(View):
    def get(self, request):
        # Register DejaVuSans font for Cyrillic support
        try:
            from reportlab.pdfbase.ttfonts import TTFont
            from reportlab.pdfbase import pdfmetrics

            # Register fonts only if not already registered
            if "DejaVuSans" not in pdfmetrics.getRegisteredFontNames():
                pdfmetrics.registerFont(TTFont("DejaVuSans", "DejaVuSans.ttf"))
                pdfmetrics.registerFont(TTFont("DejaVuSans-Bold", "DejaVuSans-Bold.ttf"))

            # Map bold/italic variants
            pdfmetrics.addMapping("DejaVuSans", 0, 0, "DejaVuSans")          # normal
            pdfmetrics.addMapping("DejaVuSans", 1, 0, "DejaVuSans-Bold")     # bold

            font_name = "DejaVuSans"
            bold_font_name = "DejaVuSans-Bold"
        except Exception as e:
            print(f"Failed to load DejaVuSans: {e}. Falling back to Helvetica.")
            font_name = "Helvetica"
            bold_font_name = "Helvetica-Bold"

        # Fetch order data
        orders = Order.objects.select_related("client", "foreman").prefetch_related("items").all().order_by("-created_at")

        # Create buffer
        buffer = BytesIO()
        doc = SimpleDocTemplate(buffer, pagesize=landscape(A4))
        elements = []

        # Define styles
        styles = getSampleStyleSheet()
        style_title = styles["Title"]
        style_heading = styles["Heading2"]
        style_body = styles["BodyText"]

        # Apply custom fonts to styles
        style_title.fontName = bold_font_name
        style_heading.fontName = bold_font_name
        style_body.fontName = font_name

        # Title
        title = Paragraph("Order List", style_title)
        elements.append(title)
        elements.append(Spacer(1, 0.2 * inch))

        # Report generation date
        date_str = datetime.now().strftime("%d.%m.%Y %H:%M")
        date_paragraph = Paragraph(f"Generated on: {date_str}", style_body)
        elements.append(date_paragraph)
        elements.append(Spacer(1, 0.3 * inch))

        # Table data
        data = [
            ["#", "Number", "Client", "Status", "Priority", "Deadline", "Foreman", "Created"]
        ]

        for idx, order in enumerate(orders, start=1):
            client_name = order.client.name if order.client else "—"
            foreman_name = order.foreman.full_name if order.foreman else "—"
            deadline = order.deadline.strftime("%d.%m.%Y") if order.deadline else "—"
            created = order.created_at.strftime("%d.%m.%Y")

            data.append([
                str(idx),
                order.number,
                client_name,
                order.status,
                order.priority,
                deadline,
                foreman_name,
                created
            ])

        # Create and style main table
        table = Table(data)
        table.setStyle(TableStyle([
            ('BACKGROUND', (0, 0), (-1, 0), colors.grey),
            ('TEXTCOLOR', (0, 0), (-1, 0), colors.whitesmoke),
            ('ALIGN', (0, 0), (-1, -1), 'CENTER'),
            ('FONTNAME', (0, 0), (-1, 0), bold_font_name),
            ('FONTSIZE', (0, 0), (-1, 0), 10),
            ('BOTTOMPADDING', (0, 0), (-1, 0), 12),
            ('BACKGROUND', (0, 1), (-1, -1), colors.beige),
            ('GRID', (0, 0), (-1, -1), 1, colors.black),
            ('FONTSIZE', (0, 1), (-1, -1), 8),
            ('VALIGN', (0, 0), (-1, -1), 'MIDDLE'),
            ('FONTNAME', (0, 1), (-1, -1), font_name),
        ]))

        elements.append(table)

        # Order details section
        elements.append(PageBreak())
        elements.append(Paragraph("Order Details", style_heading))
        elements.append(Spacer(1, 0.2 * inch))

        for order in orders:
            elements.append(Paragraph(f"Order #{order.number} — Status: {order.status}", style_body))
            if order.items.exists():
                item_data = [["Part", "Material", "Qty", "Blueprint", "Notes"]]
                for item in order.items.all():
                    filename = item.blueprint_file.filename if item.blueprint_file else "—"
                    item_data.append([
                        item.part_name,
                        item.material or "—",
                        str(item.quantity),
                        filename,
                        item.notes or "—"
                    ])
                item_table = Table(item_data, colWidths=[1.5*inch, 1*inch, 0.7*inch, 1.5*inch, 2*inch])
                item_table.setStyle(TableStyle([
                    ('BACKGROUND', (0, 0), (-1, 0), colors.lightgrey),
                    ('GRID', (0, 0), (-1, -1), 0.5, colors.grey),
                    ('FONTSIZE', (0, 0), (-1, -1), 8),
                    ('ALIGN', [2], (0, 0), (-1, -1), 'CENTER'),
                    ('FONTNAME', (0, 0), (-1, -1), font_name),
                ]))
                elements.append(item_table)
            else:
                elements.append(Paragraph("No items.", style_body))
            elements.append(Spacer(1, 0.3 * inch))

        # Build PDF
        doc.build(elements)

        buffer.seek(0)
        response = HttpResponse(buffer, content_type='application/pdf')
        response['Content-Disposition'] = f'attachment; filename="orders_export_{date_str}.pdf"'

        return response
    

class OrderStatsAPIView(APIView):
    permission_classes = [AllowAny]

    def get(self, request):
        from_param = request.query_params.get("from")
        to_param = request.query_params.get("to")
        days_param = request.query_params.get("days", "5")

        # Установка значений по умолчанию
        end_date = timezone.now().date()
        try:
            days = int(days_param)
            if days < 1:
                days = 5
        except ValueError:
            days = 5

        start_date = end_date - timedelta(days=days - 1)

        # Если переданы from и to — пытаемся использовать
        if from_param and to_param:
            try:
                parsed_start = datetime.strptime(from_param, "%Y-%m-%d").date()
                parsed_end = datetime.strptime(to_param, "%Y-%m-%d").date()

                if parsed_start <= parsed_end:
                    start_date = parsed_start
                    end_date = parsed_end
                else:
                    start_date = parsed_end
                    end_date = parsed_start

            except ValueError:
                # Если даты некорректны — игнорируем и оставляем значения по умолчанию
                pass

        # Теперь start_date и end_date гарантированно определены
        print("Start date:", start_date)
        print("End date:", end_date)

        # Агрегация заказов по датам
        order_stats = (
            Order.objects
            .filter(created_at__date__gte=start_date, created_at__date__lte=end_date)
            .annotate(date=TruncDate('created_at'))
            .values('date')
            .annotate(count=Count('id'))
            .order_by('date')
        )

        # Формируем полный диапазон дат
        delta = (end_date - start_date).days + 1
        date_range = [start_date + timedelta(days=i) for i in range(delta)]
        stats_dict = {item['date']: item['count'] for item in order_stats}

        # Формируем результат
        dates = [date.strftime("%Y-%m-%d") for date in date_range]
        counts = [stats_dict.get(date, 0) for date in date_range]

        return Response({
            "dates": dates,
            "order_counts": counts,
            "period_days": len(dates),
            "total_orders": sum(counts)
        })
