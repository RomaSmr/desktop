# models.py

from django.db import models
import uuid
from django.utils import timezone


def generate_uuid():
    return uuid.uuid4()


# 1. Users
class User(models.Model):
    ROLE_CHOICES = [
        ('Manager', 'Manager'),
        ('Supervisor', 'Supervisor'),
        ('Technologist', 'Technologist'),
    ]

    id = models.UUIDField(primary_key=True, default=generate_uuid, editable=False)
    login = models.TextField(unique=True, null=False)
    password_hash = models.TextField(null=False)
    full_name = models.TextField(blank=True, null=True)
    role = models.CharField(max_length=15, choices=ROLE_CHOICES, null=False)
    email = models.TextField(blank=True, null=True)
    created_at = models.DateTimeField(default=timezone.now)
    updated_at = models.DateTimeField(default=timezone.now)

    def save(self, *args, **kwargs):
        self.updated_at = timezone.now()
        super().save(*args, **kwargs)

    def __str__(self):
        return f"{self.full_name} ({self.role})"

    class Meta:
        db_table = 'users'


# 2. Clients
class Client(models.Model):
    id = models.UUIDField(primary_key=True, default=generate_uuid, editable=False)
    name = models.TextField(unique=True, null=False)
    contact_person = models.TextField(blank=True, null=True)
    phone = models.TextField(blank=True, null=True)
    email = models.TextField(blank=True, null=True)

    def __str__(self):
        return self.name

    class Meta:
        db_table = 'clients'


# 3. Orders
class Order(models.Model):
    STATUS_CHOICES = [
        ('Pending', 'Pending'),
        ('In Progress', 'In Progress'),
        ('Under Review', 'Under Review'),
        ('Completed', 'Completed'),
    ]
    PRIORITY_CHOICES = [
        ('Low', 'Low'),
        ('Medium', 'Medium'),
        ('High', 'High'),
    ]

    id = models.UUIDField(primary_key=True, default=generate_uuid, editable=False)
    number = models.TextField(unique=True, null=False)
    client = models.ForeignKey(Client, on_delete=models.SET_NULL, null=True, related_name='orders')
    status = models.CharField(max_length=20, choices=STATUS_CHOICES, default='Pending')
    priority = models.CharField(max_length=10, choices=PRIORITY_CHOICES, default='Medium')
    deadline = models.DateField(null=True, blank=True)
    foreman = models.ForeignKey(User, on_delete=models.SET_NULL, null=True, related_name='managed_orders')
    created_at = models.DateTimeField(default=timezone.now)
    updated_at = models.DateTimeField(default=timezone.now)
    completed_at = models.DateTimeField(null=True, blank=True)

    def save(self, *args, **kwargs):
        self.updated_at = timezone.now()
        super().save(*args, **kwargs)

    def __str__(self):
        return f"Order {self.number} - {self.status}"

    class Meta:
        db_table = 'orders'


# 4. Order Items (Specification)
class OrderItem(models.Model):
    id = models.UUIDField(primary_key=True, default=generate_uuid, editable=False)
    order = models.ForeignKey(Order, on_delete=models.CASCADE, related_name='items')
    part_name = models.TextField(null=False)
    material = models.TextField(blank=True, null=True)
    quantity = models.PositiveIntegerField()
    blueprint_file = models.ForeignKey('File', on_delete=models.SET_NULL, null=True, related_name='used_in_items')
    notes = models.TextField(blank=True, null=True)

    def __str__(self):
        return f"{self.part_name} ({self.quantity})"

    class Meta:
        db_table = 'order_items'

    def clean(self):
        from django.core.exceptions import ValidationError
        if self.quantity <= 0:
            raise ValidationError({'quantity': 'Quantity must be greater than 0.'})


# 5. Files (Blueprints, Photos, etc.)
class File(models.Model):
    id = models.UUIDField(primary_key=True, default=generate_uuid, editable=False)
    filename = models.TextField(null=False)
    mime_type = models.TextField(blank=True, null=True)
    file_path = models.TextField(null=False)  # путь к файлу на сервере
    uploaded_by = models.ForeignKey(User, on_delete=models.SET_NULL, null=True, related_name='uploaded_files')
    uploaded_at = models.DateTimeField(default=timezone.now)
    size_bytes = models.BigIntegerField()

    def __str__(self):
        return self.filename

    class Meta:
        db_table = 'files'


# 6. Equipment
class Equipment(models.Model):
    TYPE_CHOICES = [
        ('Lathe', 'Lathe'),
        ('Milling', 'Milling'),
        ('CNC', 'CNC'),
        ('Other', 'Other'),
    ]
    STATUS_CHOICES = [
        ('Operational', 'Operational'),
        ('Under Repair', 'Under Repair'),
        ('Idle', 'Idle'),
    ]

    id = models.UUIDField(primary_key=True, default=generate_uuid, editable=False)
    name = models.TextField(null=False)
    type = models.CharField(max_length=20, choices=TYPE_CHOICES)
    status = models.CharField(max_length=20, choices=STATUS_CHOICES, default='Operational')
    last_maintenance = models.DateField(null=True, blank=True)
    notes = models.TextField(blank=True, null=True)

    def __str__(self):
        return f"{self.name} ({self.type}) - {self.status}"

    class Meta:
        db_table = 'equipment'


# 7. Issues / Defects
class Issue(models.Model):
    TYPE_CHOICES = [
        ('Defect', 'Defect'),
        ('Downtime', 'Downtime'),
        ('No Materials', 'No Materials'),
    ]

    id = models.UUIDField(primary_key=True, default=generate_uuid, editable=False)
    order = models.ForeignKey(Order, on_delete=models.CASCADE, related_name='issues')
    type = models.CharField(max_length=20, choices=TYPE_CHOICES)
    reason = models.TextField(null=True, blank=True)
    quantity_affected = models.IntegerField(null=True, blank=True)
    photo_file = models.ForeignKey(File, on_delete=models.SET_NULL, null=True, related_name='issue_photos')
    comment = models.TextField(blank=True, null=True)
    reported_by = models.ForeignKey(User, on_delete=models.SET_NULL, null=True, related_name='reported_issues')
    reported_at = models.DateTimeField(default=timezone.now)
    resolved = models.BooleanField(default=False)
    resolved_at = models.DateTimeField(null=True, blank=True)
    resolved_by = models.ForeignKey(User, on_delete=models.SET_NULL, null=True, related_name='resolved_issues')

    def __str__(self):
        return f"{self.type} in order {self.order.number}"

    class Meta:
        db_table = 'issues'


# 8. Audit Log
class AuditLog(models.Model):
    id = models.UUIDField(primary_key=True, default=generate_uuid, editable=False)
    user = models.ForeignKey(User, on_delete=models.SET_NULL, null=True, related_name='audit_logs')
    action = models.TextField()
    entity = models.TextField()  # например, "Order", "Client"
    entity_id = models.UUIDField()  # ID сущности, которую изменили
    details = models.JSONField()  # дополнительные данные в JSON
    timestamp = models.DateTimeField(default=timezone.now)

    def __str__(self):
        return f"{self.action} on {self.entity} at {self.timestamp}"

    class Meta:
        db_table = 'audit_log'
        indexes = [
            models.Index(fields=['entity', 'entity_id']),
            models.Index(fields=['timestamp']),
        ]


# 9. Notifications (in-app)
class Notification(models.Model):
    TYPE_CHOICES = [
        ('Info', 'Info'),
        ('Warning', 'Warning'),
        ('Error', 'Error'),
    ]

    id = models.UUIDField(primary_key=True, default=generate_uuid, editable=False)
    user = models.ForeignKey(User, on_delete=models.CASCADE, related_name='notifications')
    title = models.TextField(null=False)
    message = models.TextField(null=False)
    type = models.CharField(max_length=10, choices=TYPE_CHOICES)
    related_order = models.ForeignKey(Order, on_delete=models.SET_NULL, null=True, related_name='notifications')
    is_read = models.BooleanField(default=False)
    created_at = models.DateTimeField(default=timezone.now)

    def __str__(self):
        return f"{self.type}: {self.title}"

    class Meta:
        db_table = 'notifications'
        indexes = [
            models.Index(fields=['user', 'is_read']),
            models.Index(fields=['created_at']),
        ]
